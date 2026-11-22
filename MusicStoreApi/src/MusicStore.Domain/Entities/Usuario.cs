namespace MusicStore.Domain.Entities;

public class Usuario
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string PasswordSalt { get; set; } = string.Empty;
    public string Rol { get; set; } = "Usuario";
    public string? Descripcion { get; set; }
    public string? Carrera { get; set; }
    public bool Verificado { get; set; }
    public string? CodigoVerificacion { get; set; }
    public string? FotoFileName { get; set; }
    public string? FcmToken { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    public ICollection<Grupo> GruposPropios { get; set; } = new List<Grupo>();
    public ICollection<GrupoMiembro> Membresias { get; set; } = new List<GrupoMiembro>();
    public ICollection<Multimedia> Multimedia { get; set; } = new List<Multimedia>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
