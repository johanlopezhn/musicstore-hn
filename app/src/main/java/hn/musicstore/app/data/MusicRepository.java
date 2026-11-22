package hn.musicstore.app.data;

import android.content.ContentResolver;
import android.content.Context;
import android.net.Uri;

import androidx.annotation.NonNull;
import androidx.lifecycle.LiveData;
import androidx.lifecycle.MutableLiveData;

import java.util.List;
import java.util.function.Consumer;

import hn.musicstore.app.util.ApiError;
import hn.musicstore.app.util.FileUtil;
import hn.musicstore.app.util.PushTokenHelper;
import hn.musicstore.app.util.Resource;
import hn.musicstore.app.util.UriRequestBody;
import okhttp3.MediaType;
import okhttp3.MultipartBody;
import okhttp3.RequestBody;
import retrofit2.Call;
import retrofit2.Callback;
import retrofit2.Response;

/** Único punto de acceso a la API. Los ViewModels lo usan y las pantallas observan el resultado. */
public class MusicRepository {
    private static final String NO_CONNECTION = "No se pudo conectar con el servidor. Revisa tu internet";

    private final ApiService api;
    private final SessionManager session;

    public MusicRepository(ApiService api, SessionManager session) {
        this.api = api;
        this.session = session;
    }

    // ---------- Utilidades ----------
    private <T> void enqueue(Call<T> call, MutableLiveData<Resource<T>> live, Consumer<T> onSuccess) {
        call.enqueue(new Callback<T>() {
            @Override
            public void onResponse(@NonNull Call<T> c, @NonNull Response<T> r) {
                if (r.isSuccessful()) {
                    T body = r.body();
                    if (onSuccess != null && body != null) onSuccess.accept(body);
                    live.setValue(Resource.success(body));
                } else {
                    live.setValue(Resource.error(ApiError.parse(r), r.code()));
                }
            }

            @Override
            public void onFailure(@NonNull Call<T> c, @NonNull Throwable t) {
                live.setValue(Resource.error(NO_CONNECTION, 0));
            }
        });
    }

    private <T> LiveData<Resource<T>> call(Call<T> call) {
        MutableLiveData<Resource<T>> live = new MutableLiveData<>(Resource.loading());
        enqueue(call, live, null);
        return live;
    }

    private static RequestBody text(String value) {
        return RequestBody.create(value, MediaType.parse("text/plain"));
    }

    // ---------- Auth ----------
    public LiveData<Resource<Models.AuthResponse>> login(String email, String password) {
        MutableLiveData<Resource<Models.AuthResponse>> live = new MutableLiveData<>(Resource.loading());
        PushTokenHelper.fetch(fcm ->
                enqueue(api.login(new Models.LoginRequest(email, password, fcm)), live, session::saveAuth));
        return live;
    }

    public LiveData<Resource<Models.MessageResponse>> register(String nombre, String email, String password) {
        return call(api.register(new Models.RegisterRequest(nombre, email, password)));
    }

    public LiveData<Resource<Models.MessageResponse>> verifyEmail(String email, String codigo) {
        return call(api.verifyEmail(new Models.VerifyEmailRequest(email, codigo)));
    }

    public LiveData<Resource<Models.MessageResponse>> resendVerification(String email) {
        return call(api.resendVerification(new Models.EmailRequest(email)));
    }

    public LiveData<Resource<Models.MessageResponse>> forgotPassword(String email) {
        return call(api.forgotPassword(new Models.EmailRequest(email)));
    }

    public LiveData<Resource<Models.MessageResponse>> resetPassword(String email, String codigo, String nueva) {
        return call(api.resetPassword(new Models.ResetPasswordRequest(email, codigo, nueva)));
    }

    /** Cierra la sesión en el servidor y luego la borra del teléfono (aunque falle la red). */
    public void logout(Runnable done) {
        String refresh = session.getRefreshToken();
        if (refresh == null) {
            session.clear();
            done.run();
            return;
        }
        api.logout(new Models.RefreshRequest(refresh)).enqueue(new Callback<Models.MessageResponse>() {
            @Override
            public void onResponse(@NonNull Call<Models.MessageResponse> c, @NonNull Response<Models.MessageResponse> r) {
                session.clear();
                done.run();
            }

            @Override
            public void onFailure(@NonNull Call<Models.MessageResponse> c, @NonNull Throwable t) {
                session.clear();
                done.run();
            }
        });
    }

    // ---------- Perfil ----------
    public LiveData<Resource<Models.UsuarioDto>> getPerfil() {
        return call(api.getPerfil());
    }

    public LiveData<Resource<Models.UsuarioDto>> updatePerfil(String nombre, String descripcion, String carrera) {
        MutableLiveData<Resource<Models.UsuarioDto>> live = new MutableLiveData<>(Resource.loading());
        enqueue(api.updatePerfil(new Models.UpdatePerfilRequest(nombre, descripcion, carrera)), live,
                u -> session.saveName(u.nombre));
        return live;
    }

    public LiveData<Resource<Models.UsuarioDto>> cambiarFoto(Context context, Uri uri) {
        ContentResolver cr = context.getContentResolver();
        FileUtil.FileInfo info = FileUtil.resolve(cr, uri);
        String mime = info.mime != null ? info.mime : "image/jpeg";
        MultipartBody.Part part = MultipartBody.Part.createFormData(
                "archivo", info.name, new UriRequestBody(cr, uri, mime, info.size));
        return call(api.cambiarFoto(part));
    }

    /** Envía el token FCM al servidor (se ignora el resultado). */
    public void updateFcmToken(String token) {
        if (token == null || !session.isLoggedIn()) return;
        api.updateFcmToken(new Models.FcmTokenRequest(token)).enqueue(new Callback<Models.MessageResponse>() {
            @Override
            public void onResponse(@NonNull Call<Models.MessageResponse> c, @NonNull Response<Models.MessageResponse> r) { }

            @Override
            public void onFailure(@NonNull Call<Models.MessageResponse> c, @NonNull Throwable t) { }
        });
    }

    // ---------- Grupos ----------
    public LiveData<Resource<List<Models.GrupoDto>>> listarGrupos() {
        return call(api.listarGrupos());
    }

    public LiveData<Resource<Models.GrupoDetalleDto>> crearGrupo(String nombre, String descripcion) {
        return call(api.crearGrupo(new Models.CrearGrupoRequest(nombre, descripcion)));
    }

    public LiveData<Resource<Models.GrupoDetalleDto>> obtenerGrupo(int id) {
        return call(api.obtenerGrupo(id));
    }

    public LiveData<Resource<Models.MessageResponse>> agregarMiembro(int grupoId, String email) {
        return call(api.agregarMiembro(grupoId, new Models.AgregarMiembroRequest(email)));
    }

    public LiveData<Resource<Models.MessageResponse>> quitarMiembro(int grupoId, int usuarioId) {
        return call(api.quitarMiembro(grupoId, usuarioId));
    }

    public LiveData<Resource<Models.MessageResponse>> eliminarGrupo(int grupoId) {
        return call(api.eliminarGrupo(grupoId));
    }

    // ---------- Multimedia ----------
    public LiveData<Resource<Models.PagedResult<Models.MultimediaDto>>> feed(int page, int pageSize) {
        return call(api.feed(page, pageSize));
    }

    /** Sube un MP3/MP4. visibilidad: "Privado" o "Grupo" (con grupoId). */
    public LiveData<Resource<Models.MultimediaDto>> subir(Context context, Uri uri, String fileName, String mime,
                                                           long size, String titulo, String visibilidad, Integer grupoId) {
        ContentResolver cr = context.getContentResolver();
        MultipartBody.Part part = MultipartBody.Part.createFormData(
                "archivo", fileName, new UriRequestBody(cr, uri, mime, size));
        RequestBody grupo = grupoId == null ? null : text(String.valueOf(grupoId));
        return call(api.subir(part, text(titulo), text(visibilidad), grupo));
    }

    public LiveData<Resource<Models.MessageResponse>> eliminarMultimedia(int id) {
        return call(api.eliminarMultimedia(id));
    }
}
