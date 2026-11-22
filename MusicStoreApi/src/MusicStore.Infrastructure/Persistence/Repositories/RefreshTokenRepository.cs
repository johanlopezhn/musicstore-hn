using Microsoft.EntityFrameworkCore;
using MusicStore.Application.Common.Interfaces.Repositories;
using MusicStore.Domain.Entities;

namespace MusicStore.Infrastructure.Persistence.Repositories;

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly AppDbContext _db;
    public RefreshTokenRepository(AppDbContext db) => _db = db;

    public Task<RefreshToken?> GetByValueAsync(string token, CancellationToken cancellationToken = default)
        => _db.RefreshTokens.Include(t => t.Usuario).FirstOrDefaultAsync(t => t.Token == token, cancellationToken);

    public Task<List<RefreshToken>> GetActiveByUserAsync(int usuarioId, CancellationToken cancellationToken = default)
        => _db.RefreshTokens.Where(t => t.UsuarioId == usuarioId && !t.Revocado).ToListAsync(cancellationToken);

    public void Add(RefreshToken token) => _db.RefreshTokens.Add(token);
}
