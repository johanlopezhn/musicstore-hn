using MusicStore.Domain.Entities;

namespace MusicStore.Application.Common.Interfaces.Repositories;

public interface IUsuarioRepository
{
    Task<Usuario?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Usuario?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> IsAdminAsync(int id, CancellationToken cancellationToken = default);
    Task<int> CountAsync(CancellationToken cancellationToken = default);
    Task<string?> GetFotoFileNameAsync(int id, CancellationToken cancellationToken = default);
    void Add(Usuario usuario);
    void Remove(Usuario usuario);
}
