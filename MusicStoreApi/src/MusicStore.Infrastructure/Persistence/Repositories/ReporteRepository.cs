using Microsoft.EntityFrameworkCore;
using MusicStore.Application.Common.Interfaces.Repositories;
using MusicStore.Domain.Entities;

namespace MusicStore.Infrastructure.Persistence.Repositories;

public sealed class ReporteRepository : IReporteRepository
{
    private readonly AppDbContext _db;
    public ReporteRepository(AppDbContext db) => _db = db;

    public Task<List<Reporte>> ListPendientesAsync(CancellationToken cancellationToken = default)
        => _db.Reportes
            .Include(r => r.Multimedia)
            .Include(r => r.ReportadoPor)
            .Where(r => !r.Resuelto)
            .OrderByDescending(r => r.Fecha)
            .ToListAsync(cancellationToken);

    public Task<Reporte?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _db.Reportes.Include(r => r.Multimedia).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public void Add(Reporte reporte) => _db.Reportes.Add(reporte);
    public void Remove(Reporte reporte) => _db.Reportes.Remove(reporte);
}
