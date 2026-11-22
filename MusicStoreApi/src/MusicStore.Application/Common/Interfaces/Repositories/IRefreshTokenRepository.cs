using MusicStore.Domain.Entities;

namespace MusicStore.Application.Common.Interfaces.Repositories;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByValueAsync(string token, CancellationToken cancellationToken = default);
    Task<List<RefreshToken>> GetActiveByUserAsync(int usuarioId, CancellationToken cancellationToken = default);
    void Add(RefreshToken token);
}
