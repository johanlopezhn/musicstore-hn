using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MusicStore.Application.Common.Exceptions;
using MusicStore.Application.Common.Models;
using MusicStore.Application.Services;

namespace MusicStore.Api.Controllers;

[Authorize]
[Route("api/multimedia")]
public class MultimediaController : ApiControllerBase
{
    private const long MaxUploadBytes = 200L * 1024 * 1024;
    private const long MaxRequestBytes = 220L * 1024 * 1024;

    private readonly MultimediaService _multimedia;

    public MultimediaController(MultimediaService multimedia)
    {
        _multimedia = multimedia;
    }

    [HttpPost]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<MultimediaDto> Upload(
        [FromForm] IFormFile? archivo,
        [FromForm] string? titulo,
        [FromForm] string? visibilidad,
        [FromForm] int? grupoId,
        [FromForm] string? genero,
        [FromForm] string? etiquetas,
        [FromForm] IFormFile? miniatura,
        [FromForm] double? latitud,
        [FromForm] double? longitud,
        CancellationToken cancellationToken)
    {
        if (archivo is null || archivo.Length == 0)
            throw AppException.BadRequest("Selecciona un archivo de audio o video");

        if (archivo.Length > MaxUploadBytes)
            throw AppException.TooLarge("El archivo supera el límite de 200 MB");

        if (miniatura is not null && miniatura.Length > 2L * 1024 * 1024)
            throw AppException.TooLarge("La miniatura supera el límite de 2 MB");

        await using var stream = archivo.OpenReadStream();
        await using var thumbnailStream = miniatura?.OpenReadStream();
        return await _multimedia.UploadAsync(
            CurrentUserId,
            stream,
            archivo.FileName,
            archivo.ContentType,
            titulo,
            visibilidad,
            grupoId,
            cancellationToken,
            genero,
            etiquetas,
            thumbnailStream,
            miniatura?.FileName,
            latitud,
            longitud);
    }

    [HttpPatch("{id:int}/visibilidad")]
    public Task<MultimediaDto> UpdateVisibilidad(
        int id,
        [FromBody] CambiarVisibilidadRequest request,
        CancellationToken cancellationToken)
        => _multimedia.UpdateVisibilidadAsync(id, CurrentUserId, request.Visibilidad, request.GrupoId, cancellationToken);

    [HttpPost("{id:int}/reporte")]
    public Task<MessageResponse> Reportar(int id, [FromBody] ReportarRequest request, CancellationToken cancellationToken)
        => _multimedia.ReportarAsync(id, CurrentUserId, request.Motivo, cancellationToken);

    [HttpDelete("{id:int}")]
    public Task<MessageResponse> Delete(int id, CancellationToken cancellationToken)
        => _multimedia.DeleteAsync(id, CurrentUserId, cancellationToken);

    [HttpGet("{id:int}/stream")]
    public async Task<IActionResult> Stream(int id, CancellationToken cancellationToken)
    {
        var (path, mime) = await _multimedia.GetStreamAsync(id, CurrentUserId, cancellationToken);
        return PhysicalFile(path, mime, enableRangeProcessing: true);
    }

    [HttpGet("{id:int}/miniatura")]
    public async Task<IActionResult> Miniatura(int id, CancellationToken cancellationToken)
    {
        var path = await _multimedia.GetThumbnailPathAsync(id, CurrentUserId, cancellationToken);
        return PhysicalFile(path, "image/jpeg");
    }
}
