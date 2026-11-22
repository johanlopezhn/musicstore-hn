using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using MusicStore.Application.Common.Exceptions;
using MusicStore.Application.Common.Models;
using MusicStore.Application.Services;

namespace MusicStore.Api.Controllers;

[Authorize]
[Route("api/perfil")]
public class PerfilController : ApiControllerBase
{
    private const long MaxAvatarBytes = 8L * 1024 * 1024;
    private static readonly FileExtensionContentTypeProvider ContentTypes = new();

    private readonly PerfilService _perfil;

    public PerfilController(PerfilService perfil)
    {
        _perfil = perfil;
    }

    [HttpGet]
    public Task<UsuarioDto> Get(CancellationToken cancellationToken)
        => _perfil.GetAsync(CurrentUserId, cancellationToken);

    [HttpPut]
    public Task<UsuarioDto> Update([FromBody] UpdatePerfilRequest request, CancellationToken cancellationToken)
        => _perfil.UpdateAsync(CurrentUserId, request, cancellationToken);

    [HttpPut("foto")]
    public async Task<UsuarioDto> CambiarFoto([FromForm] IFormFile? archivo, CancellationToken cancellationToken)
    {
        if (archivo is null || archivo.Length == 0)
            throw AppException.BadRequest("Selecciona una imagen para tu perfil");

        if (!(archivo.ContentType ?? string.Empty).StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            throw AppException.BadRequest("El archivo debe ser una imagen");

        if (archivo.Length > MaxAvatarBytes)
            throw AppException.TooLarge("La imagen no debe superar 8 MB");

        await using var stream = archivo.OpenReadStream();
        return await _perfil.CambiarFotoAsync(CurrentUserId, stream, archivo.FileName, cancellationToken);
    }

    [HttpPut("fcm-token")]
    public Task<MessageResponse> UpdateFcmToken([FromBody] FcmTokenRequest request, CancellationToken cancellationToken)
        => _perfil.UpdateFcmTokenAsync(CurrentUserId, request, cancellationToken);

    [HttpGet("{id:int}/foto")]
    public async Task<IActionResult> GetFoto(int id, CancellationToken cancellationToken)
    {
        var (path, fileName, exists) = await _perfil.GetFotoAsync(id, cancellationToken);
        if (!exists) return NotFound();

        if (!ContentTypes.TryGetContentType(fileName, out var contentType))
            contentType = "image/jpeg";

        return PhysicalFile(path, contentType);
    }
}
