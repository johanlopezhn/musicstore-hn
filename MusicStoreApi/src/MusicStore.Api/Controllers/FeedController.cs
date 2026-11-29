using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MusicStore.Application.Common.Exceptions;
using MusicStore.Application.Common.Models;
using MusicStore.Application.Services;

namespace MusicStore.Api.Controllers;

[Authorize]
[Route("api/feed")]
public class FeedController : ApiControllerBase
{
    private readonly FeedService _feed;

    public FeedController(FeedService feed)
    {
        _feed = feed;
    }

    [HttpGet]
    public Task<PagedResult<MultimediaDto>> Get(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] int? grupoId = null,
        [FromQuery] string? genero = null,
        [FromQuery] string? etiqueta = null,
        [FromQuery] string? desde = null,
        [FromQuery] string? hasta = null,
        CancellationToken cancellationToken = default)
        => _feed.GetAsync(CurrentUserId, page, pageSize, grupoId, cancellationToken,
            genero, etiqueta, ParseFecha(desde, "desde"), ParseFecha(hasta, "hasta"));

    private static DateTime? ParseFecha(string? valor, string nombre)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        if (!DateTime.TryParse(valor, out var fecha))
            throw AppException.BadRequest($"La fecha '{nombre}' no es válida");
        return fecha.Kind == DateTimeKind.Utc ? fecha : fecha.ToUniversalTime();
    }
}
