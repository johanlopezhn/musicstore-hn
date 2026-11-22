using MusicStore.Domain.Entities;

namespace MusicStore.Application.Common.Interfaces.Repositories;

public interface IReporteRepository
{
    Task<List<Reporte>> ListPendientesAsync(CancellationToken cancellationToken = default);
    Task<Reporte?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    void Add(Reporte reporte);
    void Remove(Reporte reporte);
}
