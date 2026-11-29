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
    public string? Genero { get; set; }
    public string? Etiquetas { get; set; }
    public string? ThumbnailFileName { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
}
