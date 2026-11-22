namespace MusicStore.Application.Common.Interfaces.Repositories;

public interface IUnitOfWork
{
    IUsuarioRepository Usuarios { get; }
    IGrupoRepository Grupos { get; }
    IMiembroRepository Miembros { get; }
    IMultimediaRepository Multimedia { get; }
    IRefreshTokenRepository RefreshTokens { get; }
    IReporteRepository Reportes { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
