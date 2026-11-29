using MusicStore.Application.Common.Exceptions;
using MusicStore.Application.Common.Interfaces.Repositories;
using MusicStore.Application.Common.Models;

namespace MusicStore.Application.Services;

public class FeedService
{
    private readonly IUnitOfWork _uow;

    public FeedService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<PagedResult<MultimediaDto>> GetAsync(
        int userId,
        int page,
        int pageSize,
        int? grupoId,
        CancellationToken cancellationToken,
        string? genero = null,
        string? etiqueta = null,
        DateTime? desde = null,
        DateTime? hasta = null)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        if (grupoId is not null
            && !await _uow.Grupos.IsMemberOrOwnerAsync(grupoId.Value, userId, cancellationToken))
            throw AppException.Forbidden("No perteneces a ese grupo");

        var total = await _uow.Multimedia.CountForFeedAsync(userId, grupoId, cancellationToken,
            genero, etiqueta, desde, hasta);
        var items = await _uow.Multimedia.ListForFeedAsync(userId, grupoId, page, pageSize, cancellationToken,
            genero, etiqueta, desde, hasta);

        return new PagedResult<MultimediaDto>
        {
            Items = items.Select(m => m.ToDto()).ToList(),
            Page = page,
            PageSize = pageSize,
            Total = total
        };
    }
}
