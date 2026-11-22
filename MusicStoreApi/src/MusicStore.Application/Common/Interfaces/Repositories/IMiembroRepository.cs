using MusicStore.Domain.Entities;

namespace MusicStore.Application.Common.Interfaces.Repositories;

public interface IMiembroRepository
{
    Task<GrupoMiembro?> GetAsync(int grupoId, int usuarioId, CancellationToken cancellationToken = default);
    void Add(GrupoMiembro miembro);
    void Remove(GrupoMiembro miembro);
}
