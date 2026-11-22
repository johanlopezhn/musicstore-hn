namespace MusicStore.Domain.Entities;

public class Reporte
{
    public int Id { get; set; }
    public int MultimediaId { get; set; }
    public Multimedia Multimedia { get; set; } = null!;
    public int ReportadoPorId { get; set; }
    public Usuario ReportadoPor { get; set; } = null!;
    public string Motivo { get; set; } = string.Empty;
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public bool Resuelto { get; set; }
}
