using MusicStore.Domain.Entities;

namespace MusicStore.Application.Common.Interfaces.Repositories;

public interface IMultimediaRepository
{
    Task<Multimedia?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Multimedia?> GetByIdNoTrackingAsync(int id, CancellationToken cancellationToken = default);
    Task<Multimedia?> GetWithAutorAsync(int id, CancellationToken cancellationToken = default);
    Task<List<Multimedia>> GetByGrupoAsync(int grupoId, CancellationToken cancellationToken = default);
    Task<List<Multimedia>> ListForFeedAsync(int userId, int? grupoId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<int> CountForFeedAsync(int userId, int? grupoId, CancellationToken cancellationToken = default);
    Task<int> CountAsync(CancellationToken cancellationToken = default);
    void Add(Multimedia multimedia);
    void Remove(Multimedia multimedia);
}
