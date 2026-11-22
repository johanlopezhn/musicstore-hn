using Microsoft.EntityFrameworkCore;
using MusicStore.Application.Common.Interfaces.Repositories;
using MusicStore.Domain.Entities;

namespace MusicStore.Infrastructure.Persistence.Repositories;

public sealed class UsuarioRepository : IUsuarioRepository
{
    private readonly AppDbContext _db;
    public UsuarioRepository(AppDbContext db) => _db = db;

    public Task<Usuario?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<Usuario?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        => _db.Usuarios.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default)
        => _db.Usuarios.AnyAsync(u => u.Email == email, cancellationToken);

    public Task<bool> IsAdminAsync(int id, CancellationToken cancellationToken = default)
        => _db.Usuarios.AnyAsync(u => u.Id == id && u.Rol == "Administrador", cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken = default)
        => _db.Usuarios.CountAsync(cancellationToken);

    public Task<string?> GetFotoFileNameAsync(int id, CancellationToken cancellationToken = default)
        => _db.Usuarios.Where(u => u.Id == id).Select(u => u.FotoFileName).FirstOrDefaultAsync(cancellationToken);

    public void Add(Usuario usuario) => _db.Usuarios.Add(usuario);
    public void Remove(Usuario usuario) => _db.Usuarios.Remove(usuario);
}
