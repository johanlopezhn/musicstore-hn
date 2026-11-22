using MusicStore.Domain.Entities;

namespace MusicStore.Application.Common.Interfaces.Repositories;

public interface IGrupoRepository
{
    Task<Grupo?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Grupo?> GetWithMiembrosAsync(int id, CancellationToken cancellationToken = default);
    Task<Grupo?> GetDetalleAsync(int id, CancellationToken cancellationToken = default);
    Task<List<Grupo>> ListForUserAsync(int userId, CancellationToken cancellationToken = default);
    Task<bool> IsMemberOrOwnerAsync(int grupoId, int userId, CancellationToken cancellationToken = default);
    Task<int> CountAsync(CancellationToken cancellationToken = default);
    void Add(Grupo grupo);
    void Remove(Grupo grupo);
}
