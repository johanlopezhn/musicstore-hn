package hn.musicstore.app.data;

import java.util.List;

/** Modelos que coinciden con los DTOs JSON de la API (camelCase). */
public final class Models {
    private Models() { }

    // ---------- Respuestas ----------
    public static class MessageResponse {
        public String message;
    }

    public static class UsuarioDto {
        public int id;
        public String nombre;
        public String email;
        public String rol;
        public String descripcion;
        public String carrera;
        public boolean tieneFoto;
        public boolean verificado;
    }

    public static class AuthResponse {
        public String accessToken;
        public String refreshToken;
        public int expiraEnMinutos;
        public UsuarioDto usuario;
    }

    public static class MultimediaDto {
        public int id;
        public String titulo;
        public String tipo;          // "Audio" o "Video"
        public String visibilidad;   // "Privado" o "Grupo"
        public Integer grupoId;
        public int autorId;
        public String autorNombre;
        public String fechaSubida;
        public String genero;
        public String etiquetas;
        public boolean tieneMiniatura;
        public Double latitud;
        public Double longitud;
    }

    public static class PagedResult<T> {
        public List<T> items;
        public int page;
        public int pageSize;
        public int total;
    }

    public static class GrupoDto {
        public int id;
        public String nombre;
        public String descripcion;
        public int propietarioId;
        public int totalMiembros;
    }

    public static class MiembroDto {
        public int usuarioId;
        public String nombre;
        public String email;
        public String fechaUnion;
    }

    public static class GrupoDetalleDto {
        public int id;
        public String nombre;
        public String descripcion;
        public int propietarioId;
        public List<MiembroDto> miembros;
    }

    // ---------- Peticiones ----------
    public static class RegisterRequest {
        public String nombre;
        public String email;
        public String password;

        public RegisterRequest(String nombre, String email, String password) {
            this.nombre = nombre;
            this.email = email;
            this.password = password;
        }
    }

    public static class VerifyEmailRequest {
        public String email;
        public String codigo;

        public VerifyEmailRequest(String email, String codigo) {
            this.email = email;
            this.codigo = codigo;
        }
    }

    public static class EmailRequest {
        public String email;

        public EmailRequest(String email) {
            this.email = email;
        }
    }

    public static class LoginRequest {
        public String email;
        public String password;
        public String fcmToken;

        public LoginRequest(String email, String password, String fcmToken) {
            this.email = email;
            this.password = password;
            this.fcmToken = fcmToken;
        }
    }

    public static class RefreshRequest {
        public String refreshToken;

        public RefreshRequest(String refreshToken) {
            this.refreshToken = refreshToken;
        }
    }

    public static class ResetPasswordRequest {
        public String email;
        public String codigo;
        public String nuevaPassword;

        public ResetPasswordRequest(String email, String codigo, String nuevaPassword) {
            this.email = email;
            this.codigo = codigo;
            this.nuevaPassword = nuevaPassword;
        }
    }

    public static class UpdatePerfilRequest {
        public String nombre;
        public String descripcion;
        public String carrera;

        public UpdatePerfilRequest(String nombre, String descripcion, String carrera) {
            this.nombre = nombre;
            this.descripcion = descripcion;
            this.carrera = carrera;
        }
    }

    public static class FcmTokenRequest {
        public String fcmToken;

        public FcmTokenRequest(String fcmToken) {
            this.fcmToken = fcmToken;
        }
    }

    public static class CrearGrupoRequest {
        public String nombre;
        public String descripcion;

        public CrearGrupoRequest(String nombre, String descripcion) {
            this.nombre = nombre;
            this.descripcion = descripcion;
        }
    }

    public static class AgregarMiembroRequest {
        public String email;

        public AgregarMiembroRequest(String email) {
            this.email = email;
        }
    }
}
