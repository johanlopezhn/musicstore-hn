namespace MusicStore.Domain.Entities;

public class RefreshToken
{
    public int Id { get; set; }
    public string Token { get; set; } = string.Empty;
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    public DateTime Expira { get; set; }
    public bool Revocado { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
}
