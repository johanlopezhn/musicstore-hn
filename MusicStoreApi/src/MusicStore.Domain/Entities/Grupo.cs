namespace MusicStore.Domain.Entities;

public class Grupo
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int PropietarioId { get; set; }
    public Usuario Propietario { get; set; } = null!;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    public ICollection<GrupoMiembro> Miembros { get; set; } = new List<GrupoMiembro>();
    public ICollection<Multimedia> Multimedia { get; set; } = new List<Multimedia>();
}
