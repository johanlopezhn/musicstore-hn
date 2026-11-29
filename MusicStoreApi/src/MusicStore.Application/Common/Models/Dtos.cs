namespace MusicStore.Application.Common.Models;

public sealed class MessageResponse
{
    public string Message { get; set; } = string.Empty;
}

public sealed class UsuarioDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Rol { get; set; } = "Usuario";
    public string? Descripcion { get; set; }
    public string? Carrera { get; set; }
    public bool TieneFoto { get; set; }
    public bool Verificado { get; set; }
}

public sealed class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public int ExpiraEnMinutos { get; set; }
    public UsuarioDto Usuario { get; set; } = new();
}

public sealed class AdminResumenDto
{
    public int TotalUsuarios { get; set; }
    public int TotalGrupos { get; set; }
    public int TotalMultimedia { get; set; }
}

public sealed class MultimediaDto
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Tipo { get; set; } = "Audio";
    public string Visibilidad { get; set; } = "Privado";
    public int? GrupoId { get; set; }
    public int AutorId { get; set; }
    public string AutorNombre { get; set; } = string.Empty;
    public string FechaSubida { get; set; } = string.Empty;
    public string? Genero { get; set; }
    public string? Etiquetas { get; set; }
    public bool TieneMiniatura { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
}

public sealed class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int Total { get; set; }
}

public sealed class GrupoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int PropietarioId { get; set; }
    public int TotalMiembros { get; set; }
}

public sealed class MiembroDto
{
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FechaUnion { get; set; } = string.Empty;
}

public sealed class GrupoDetalleDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int PropietarioId { get; set; }
    public List<MiembroDto> Miembros { get; set; } = new();
}

public sealed class RegisterRequest
{
    public string? Nombre { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
}

public sealed class VerifyEmailRequest
{
    public string? Email { get; set; }
    public string? Codigo { get; set; }
}

public sealed class EmailRequest
{
    public string? Email { get; set; }
}

public sealed class LoginRequest
{
    public string? Email { get; set; }
    public string? Password { get; set; }
    public string? FcmToken { get; set; }
}

public sealed class RefreshRequest
{
    public string? RefreshToken { get; set; }
}

public sealed class ResetPasswordRequest
{
    public string? Email { get; set; }
    public string? Codigo { get; set; }
    public string? NuevaPassword { get; set; }
}

public sealed class UpdatePerfilRequest
{
    public string? Nombre { get; set; }
    public string? Descripcion { get; set; }
    public string? Carrera { get; set; }
}

public sealed class FcmTokenRequest
{
    public string? FcmToken { get; set; }
}

public sealed class CambiarVisibilidadRequest
{
    public string? Visibilidad { get; set; }
    public int? GrupoId { get; set; }
}

public sealed class CrearGrupoRequest
{
    public string? Nombre { get; set; }
    public string? Descripcion { get; set; }
}

public sealed class AgregarMiembroRequest
{
    public string? Email { get; set; }
}

public sealed class ReportarRequest
{
    public string? Motivo { get; set; }
}

public sealed class ReporteDto
{
    public int Id { get; set; }
    public int MultimediaId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string ReportadoPor { get; set; } = string.Empty;
    public string Motivo { get; set; } = string.Empty;
    public string Fecha { get; set; } = string.Empty;
}
