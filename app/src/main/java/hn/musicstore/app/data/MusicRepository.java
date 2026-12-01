package hn.musicstore.app.data;

import android.content.ContentResolver;
import android.content.Context;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Matrix;
import android.net.Uri;
import android.os.Handler;
import android.os.Looper;

import androidx.annotation.NonNull;
import androidx.exifinterface.media.ExifInterface;
import androidx.lifecycle.LiveData;
import androidx.lifecycle.MutableLiveData;

import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.util.List;
import java.util.concurrent.atomic.AtomicBoolean;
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
    private static final String TIMEOUT = "La conexión tardó demasiado. Intenta de nuevo";
    private static final long REQUEST_TIMEOUT_MS = 20_000;

    private final Handler mainHandler = new Handler(Looper.getMainLooper());
    private final ApiService api;
    private final SessionManager session;

    public MusicRepository(ApiService api, SessionManager session) {
        this.api = api;
        this.session = session;
    }

    // ---------- Utilidades ----------
    private <T> void enqueue(Call<T> call, MutableLiveData<Resource<T>> live, Consumer<T> onSuccess) {
        enqueue(call, live, onSuccess, REQUEST_TIMEOUT_MS);
    }

    private <T> void enqueue(Call<T> call, MutableLiveData<Resource<T>> live, Consumer<T> onSuccess,
                             long timeoutMs) {
        AtomicBoolean done = new AtomicBoolean(false);
        Runnable timeout = () -> {
            if (done.compareAndSet(false, true)) {
                call.cancel();
                live.setValue(Resource.error(TIMEOUT, 0));
            }
        };
        if (timeoutMs > 0) mainHandler.postDelayed(timeout, timeoutMs);

        call.enqueue(new Callback<T>() {
            private boolean finish() {
                mainHandler.removeCallbacks(timeout);
                return done.compareAndSet(false, true);
            }

            @Override
            public void onResponse(@NonNull Call<T> c, @NonNull Response<T> r) {
                if (!finish()) return;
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
                if (!finish()) return;
                live.setValue(Resource.error(NO_CONNECTION, 0));
            }
        });
    }

    private <T> LiveData<Resource<T>> call(Call<T> call) {
        return call(call, null);
    }

    private <T> LiveData<Resource<T>> call(Call<T> call, Consumer<T> onSuccess) {
        return call(call, onSuccess, REQUEST_TIMEOUT_MS);
    }

    private <T> LiveData<Resource<T>> call(Call<T> call, Consumer<T> onSuccess, long timeoutMs) {
        MutableLiveData<Resource<T>> live = new MutableLiveData<>(Resource.loading());
        enqueue(call, live, onSuccess, timeoutMs);
        return live;
    }

    private static RequestBody text(String value) {
        return RequestBody.create(value, MediaType.parse("text/plain"));
    }

    // ---------- Auth ----------
    public LiveData<Resource<Models.AuthResponse>> login(String email, String password) {
        return call(api.login(new Models.LoginRequest(email, password, null)), auth -> {
            session.saveAuth(auth);
            PushTokenHelper.fetch(token -> updateFcmToken(token));
        });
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
        return call(api.cambiarFoto(compressedPhoto(context, uri)), null, 0);
    }

    private MultipartBody.Part compressedPhoto(Context context, Uri uri) {
        ContentResolver cr = context.getContentResolver();
        FileUtil.FileInfo info = FileUtil.resolve(cr, uri);
        try (InputStream in = cr.openInputStream(uri)) {
            Bitmap bitmap = BitmapFactory.decodeStream(in);
            if (bitmap == null) throw new IllegalArgumentException("Imagen no válida");
            bitmap = scale(rotate(bitmap, rotation(cr, uri)), 1024);
            ByteArrayOutputStream out = new ByteArrayOutputStream();
            bitmap.compress(Bitmap.CompressFormat.JPEG, 82, out);
            RequestBody body = RequestBody.create(out.toByteArray(), MediaType.parse("image/jpeg"));
            return MultipartBody.Part.createFormData("archivo", "perfil.jpg", body);
        } catch (Exception e) {
            String mime = info.mime != null ? info.mime : "image/jpeg";
            return MultipartBody.Part.createFormData(
                    "archivo", info.name, new UriRequestBody(cr, uri, mime, info.size));
        }
    }

    private int rotation(ContentResolver cr, Uri uri) {
        try (InputStream in = cr.openInputStream(uri)) {
            ExifInterface exif = new ExifInterface(in);
            switch (exif.getAttributeInt(ExifInterface.TAG_ORIENTATION, ExifInterface.ORIENTATION_NORMAL)) {
                case ExifInterface.ORIENTATION_ROTATE_90: return 90;
                case ExifInterface.ORIENTATION_ROTATE_180: return 180;
                case ExifInterface.ORIENTATION_ROTATE_270: return 270;
                default: return 0;
            }
        } catch (Exception e) {
            return 0;
        }
    }

    private Bitmap rotate(Bitmap bitmap, int degrees) {
        if (degrees == 0) return bitmap;
        Matrix matrix = new Matrix();
        matrix.postRotate(degrees);
        Bitmap result = Bitmap.createBitmap(bitmap, 0, 0, bitmap.getWidth(), bitmap.getHeight(), matrix, true);
        bitmap.recycle();
        return result;
    }

    private Bitmap scale(Bitmap bitmap, int max) {
        float ratio = Math.min(1f, (float) max / Math.max(bitmap.getWidth(), bitmap.getHeight()));
        if (ratio >= 1f) return bitmap;
        Bitmap result = Bitmap.createScaledBitmap(bitmap,
                Math.round(bitmap.getWidth() * ratio), Math.round(bitmap.getHeight() * ratio), true);
        bitmap.recycle();
        return result;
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
    public LiveData<Resource<Models.PagedResult<Models.MultimediaDto>>> feed(
            int page, int pageSize, String genero, String etiqueta, String desde) {
        return call(api.feed(page, pageSize, emptyToNull(genero), emptyToNull(etiqueta), emptyToNull(desde)));
    }

    /** Sube un MP3/MP4. visibilidad: "Privado" o "Grupo" (con grupoId). */
    public LiveData<Resource<Models.MultimediaDto>> subir(Context context, Uri uri, String fileName, String mime,
                                                            long size, String titulo, String visibilidad, Integer grupoId,
                                                            String genero, String etiquetas, Uri miniatura,
                                                            Double latitud, Double longitud) {
        ContentResolver cr = context.getContentResolver();
        MultipartBody.Part part = MultipartBody.Part.createFormData(
                "archivo", fileName, new UriRequestBody(cr, uri, mime, size));
        RequestBody grupo = grupoId == null ? null : text(String.valueOf(grupoId));
        MultipartBody.Part thumbPart = null;
        if (miniatura != null) {
            FileUtil.FileInfo thumb = FileUtil.resolve(cr, miniatura);
            thumbPart = MultipartBody.Part.createFormData(
                    "miniatura", "miniatura.jpg", new UriRequestBody(cr, miniatura, "image/jpeg", thumb.size));
        }
        return call(api.subir(part, text(titulo), text(visibilidad), grupo,
                genero == null || genero.isEmpty() ? null : text(genero),
                etiquetas == null || etiquetas.isEmpty() ? null : text(etiquetas),
                thumbPart,
                latitud == null ? null : text(String.valueOf(latitud)),
                longitud == null ? null : text(String.valueOf(longitud))), null, 0);
    }

    private static String emptyToNull(String value) {
        return value == null || value.trim().isEmpty() ? null : value.trim();
    }

    public LiveData<Resource<Models.MessageResponse>> eliminarMultimedia(int id) {
        return call(api.eliminarMultimedia(id));
    }
}
