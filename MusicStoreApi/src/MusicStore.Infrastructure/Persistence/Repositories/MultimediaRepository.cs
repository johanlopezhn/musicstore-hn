using Microsoft.EntityFrameworkCore;
using MusicStore.Application.Common.Interfaces.Repositories;
using MusicStore.Domain.Entities;

namespace MusicStore.Infrastructure.Persistence.Repositories;

public sealed class MultimediaRepository : IMultimediaRepository
{
    private readonly AppDbContext _db;
    public MultimediaRepository(AppDbContext db) => _db = db;

    public Task<Multimedia?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _db.Multimedia.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<Multimedia?> GetByIdNoTrackingAsync(int id, CancellationToken cancellationToken = default)
        => _db.Multimedia.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<Multimedia?> GetWithAutorAsync(int id, CancellationToken cancellationToken = default)
        => _db.Multimedia.Include(m => m.Autor).FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<List<Multimedia>> GetByGrupoAsync(int grupoId, CancellationToken cancellationToken = default)
        => _db.Multimedia.Where(m => m.GrupoId == grupoId).ToListAsync(cancellationToken);

    public Task<List<Multimedia>> ListForFeedAsync(
        int userId, int? grupoId, int page, int pageSize, CancellationToken cancellationToken = default,
        string? genero = null, string? etiqueta = null, DateTime? desde = null, DateTime? hasta = null)
        => FeedQuery(userId, grupoId, genero, etiqueta, desde, hasta)
            .Include(m => m.Autor)
            .OrderByDescending(m => m.FechaSubida)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

    public Task<int> CountForFeedAsync(int userId, int? grupoId, CancellationToken cancellationToken = default,
        string? genero = null, string? etiqueta = null, DateTime? desde = null, DateTime? hasta = null)
        => FeedQuery(userId, grupoId, genero, etiqueta, desde, hasta).CountAsync(cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken = default)
        => _db.Multimedia.CountAsync(cancellationToken);

    public void Add(Multimedia multimedia) => _db.Multimedia.Add(multimedia);
    public void Remove(Multimedia multimedia) => _db.Multimedia.Remove(multimedia);

    private IQueryable<Multimedia> FeedQuery(int userId, int? grupoId, string? genero, string? etiqueta,
        DateTime? desde, DateTime? hasta)
    {
        var misGrupos = _db.GrupoMiembros.Where(gm => gm.UsuarioId == userId).Select(gm => gm.GrupoId);
        var query = _db.Multimedia.Where(m => m.AutorId == userId
            || (m.Visibilidad == "Grupo" && m.GrupoId != null && misGrupos.Contains(m.GrupoId.Value)));
        if (grupoId is not null) query = query.Where(m => m.GrupoId == grupoId.Value);
        if (!string.IsNullOrWhiteSpace(genero))
        {
            var texto = genero.Trim();
            query = query.Where(m => m.Genero != null && EF.Functions.Like(m.Genero, texto));
        }
        if (!string.IsNullOrWhiteSpace(etiqueta))
        {
            var like = $"%{etiqueta.Trim()}%";
            query = query.Where(m => m.Etiquetas != null && EF.Functions.Like(m.Etiquetas, like));
        }
        if (desde is not null) query = query.Where(m => m.FechaSubida >= desde.Value);
        if (hasta is not null) query = query.Where(m => m.FechaSubida <= hasta.Value);
        return query;
    }
}
