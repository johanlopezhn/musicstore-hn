namespace MusicStore.Domain.Entities;

public class Multimedia
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Tipo { get; set; } = "Audio";
    public string Visibilidad { get; set; } = "Privado";
    public int AutorId { get; set; }
    public Usuario Autor { get; set; } = null!;
    public int? GrupoId { get; set; }
    public Grupo? Grupo { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Mime { get; set; } = "application/octet-stream";
    public DateTime FechaSubida { get; set; } = DateTime.UtcNow;
}
