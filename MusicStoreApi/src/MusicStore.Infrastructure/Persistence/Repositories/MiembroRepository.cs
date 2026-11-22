using Microsoft.EntityFrameworkCore;
using MusicStore.Application.Common.Interfaces.Repositories;
using MusicStore.Domain.Entities;

namespace MusicStore.Infrastructure.Persistence.Repositories;

public sealed class MiembroRepository : IMiembroRepository
{
    private readonly AppDbContext _db;
    public MiembroRepository(AppDbContext db) => _db = db;

    public Task<GrupoMiembro?> GetAsync(int grupoId, int usuarioId, CancellationToken cancellationToken = default)
        => _db.GrupoMiembros.FirstOrDefaultAsync(m => m.GrupoId == grupoId && m.UsuarioId == usuarioId, cancellationToken);

    public void Add(GrupoMiembro miembro) => _db.GrupoMiembros.Add(miembro);
    public void Remove(GrupoMiembro miembro) => _db.GrupoMiembros.Remove(miembro);
}
