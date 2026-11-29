package hn.musicstore.app.data;

import java.util.List;

import okhttp3.MultipartBody;
import okhttp3.RequestBody;
import retrofit2.Call;
import retrofit2.http.Body;
import retrofit2.http.DELETE;
import retrofit2.http.GET;
import retrofit2.http.Multipart;
import retrofit2.http.POST;
import retrofit2.http.PUT;
import retrofit2.http.Part;
import retrofit2.http.Path;
import retrofit2.http.Query;

/** Endpoints de la API de Music Store HN. */
public interface ApiService {

    // ---- Auth ----
    @POST("api/auth/register")
    Call<Models.MessageResponse> register(@Body Models.RegisterRequest body);

    @POST("api/auth/verify-email")
    Call<Models.MessageResponse> verifyEmail(@Body Models.VerifyEmailRequest body);

    @POST("api/auth/resend-verification")
    Call<Models.MessageResponse> resendVerification(@Body Models.EmailRequest body);

    @POST("api/auth/login")
    Call<Models.AuthResponse> login(@Body Models.LoginRequest body);

    @POST("api/auth/refresh")
    Call<Models.AuthResponse> refresh(@Body Models.RefreshRequest body);

    @POST("api/auth/forgot-password")
    Call<Models.MessageResponse> forgotPassword(@Body Models.EmailRequest body);

    @POST("api/auth/reset-password")
    Call<Models.MessageResponse> resetPassword(@Body Models.ResetPasswordRequest body);

    @POST("api/auth/logout")
    Call<Models.MessageResponse> logout(@Body Models.RefreshRequest body);

    // ---- Perfil ----
    @GET("api/perfil")
    Call<Models.UsuarioDto> getPerfil();

    @PUT("api/perfil")
    Call<Models.UsuarioDto> updatePerfil(@Body Models.UpdatePerfilRequest body);

    @Multipart
    @PUT("api/perfil/foto")
    Call<Models.UsuarioDto> cambiarFoto(@Part MultipartBody.Part archivo);

    @PUT("api/perfil/fcm-token")
    Call<Models.MessageResponse> updateFcmToken(@Body Models.FcmTokenRequest body);

    // ---- Grupos ----
    @GET("api/grupos")
    Call<List<Models.GrupoDto>> listarGrupos();

    @POST("api/grupos")
    Call<Models.GrupoDetalleDto> crearGrupo(@Body Models.CrearGrupoRequest body);

    @GET("api/grupos/{id}")
    Call<Models.GrupoDetalleDto> obtenerGrupo(@Path("id") int id);

    @POST("api/grupos/{id}/miembros")
    Call<Models.MessageResponse> agregarMiembro(@Path("id") int id, @Body Models.AgregarMiembroRequest body);

    @DELETE("api/grupos/{id}/miembros/{usuarioId}")
    Call<Models.MessageResponse> quitarMiembro(@Path("id") int id, @Path("usuarioId") int usuarioId);

    @DELETE("api/grupos/{id}")
    Call<Models.MessageResponse> eliminarGrupo(@Path("id") int id);

    // ---- Multimedia ----
    @Multipart
    @POST("api/multimedia")
    Call<Models.MultimediaDto> subir(@Part MultipartBody.Part archivo,
                                     @Part("titulo") RequestBody titulo,
                                     @Part("visibilidad") RequestBody visibilidad,
                                     @Part("grupoId") RequestBody grupoId,
                                     @Part("genero") RequestBody genero,
                                     @Part("etiquetas") RequestBody etiquetas,
                                     @Part MultipartBody.Part miniatura,
                                     @Part("latitud") RequestBody latitud,
                                     @Part("longitud") RequestBody longitud);

    @DELETE("api/multimedia/{id}")
    Call<Models.MessageResponse> eliminarMultimedia(@Path("id") int id);

    @GET("api/feed")
    Call<Models.PagedResult<Models.MultimediaDto>> feed(@Query("page") int page, @Query("pageSize") int pageSize,
                                                        @Query("genero") String genero,
                                                        @Query("etiqueta") String etiqueta,
                                                        @Query("desde") String desde);
}
