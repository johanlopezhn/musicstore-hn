using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
        CancellationToken cancellationToken = default)
        => _feed.GetAsync(CurrentUserId, page, pageSize, grupoId, cancellationToken);
}
