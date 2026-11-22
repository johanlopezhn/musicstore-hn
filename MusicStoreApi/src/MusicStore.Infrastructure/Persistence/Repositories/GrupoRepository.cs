using Microsoft.EntityFrameworkCore;
using MusicStore.Application.Common.Interfaces.Repositories;
using MusicStore.Domain.Entities;

namespace MusicStore.Infrastructure.Persistence.Repositories;

public sealed class GrupoRepository : IGrupoRepository
{
    private readonly AppDbContext _db;
    public GrupoRepository(AppDbContext db) => _db = db;

    public Task<Grupo?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _db.Grupos.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

    public Task<Grupo?> GetWithMiembrosAsync(int id, CancellationToken cancellationToken = default)
        => _db.Grupos.Include(g => g.Miembros).FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

    public Task<Grupo?> GetDetalleAsync(int id, CancellationToken cancellationToken = default)
        => _db.Grupos
            .Include(g => g.Miembros)
            .ThenInclude(m => m.Usuario)
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

    public Task<List<Grupo>> ListForUserAsync(int userId, CancellationToken cancellationToken = default)
        => _db.Grupos
            .Include(g => g.Miembros)
            .Where(g => g.PropietarioId == userId || g.Miembros.Any(m => m.UsuarioId == userId))
            .OrderBy(g => g.Nombre)
            .ToListAsync(cancellationToken);

    public Task<bool> IsMemberOrOwnerAsync(int grupoId, int userId, CancellationToken cancellationToken = default)
        => _db.Grupos.AnyAsync(
            g => g.Id == grupoId && (g.PropietarioId == userId || g.Miembros.Any(m => m.UsuarioId == userId)),
            cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken = default)
        => _db.Grupos.CountAsync(cancellationToken);

    public void Add(Grupo grupo) => _db.Grupos.Add(grupo);
    public void Remove(Grupo grupo) => _db.Grupos.Remove(grupo);
}
