using MusicStore.Application.Common.Interfaces.Repositories;

namespace MusicStore.Infrastructure.Persistence.Repositories;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;

    public UnitOfWork(AppDbContext db)
    {
        _db = db;
        Usuarios = new UsuarioRepository(db);
        Grupos = new GrupoRepository(db);
        Miembros = new MiembroRepository(db);
        Multimedia = new MultimediaRepository(db);
        RefreshTokens = new RefreshTokenRepository(db);
        Reportes = new ReporteRepository(db);
    }

    public IUsuarioRepository Usuarios { get; }
    public IGrupoRepository Grupos { get; }
    public IMiembroRepository Miembros { get; }
    public IMultimediaRepository Multimedia { get; }
    public IRefreshTokenRepository RefreshTokens { get; }
    public IReporteRepository Reportes { get; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _db.SaveChangesAsync(cancellationToken);
}
