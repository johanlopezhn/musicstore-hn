using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MusicStore.Application.Common.Models;
using MusicStore.Application.Services;

namespace MusicStore.Api.Controllers;

[Authorize]
[Route("api/grupos")]
public class GruposController : ApiControllerBase
{
    private readonly GruposService _grupos;

    public GruposController(GruposService grupos)
    {
        _grupos = grupos;
    }

    [HttpGet]
    public Task<List<GrupoDto>> GetAll(CancellationToken cancellationToken)
        => _grupos.ListAsync(CurrentUserId, cancellationToken);

    [HttpPost]
    public Task<GrupoDetalleDto> Create([FromBody] CrearGrupoRequest request, CancellationToken cancellationToken)
        => _grupos.CreateAsync(CurrentUserId, request, cancellationToken);

    [HttpGet("{id:int}")]
    public Task<GrupoDetalleDto> Get(int id, CancellationToken cancellationToken)
        => _grupos.GetAsync(id, CurrentUserId, cancellationToken);

    [HttpPost("{id:int}/miembros")]
    public Task<MessageResponse> AddMember(int id, [FromBody] AgregarMiembroRequest request, CancellationToken cancellationToken)
        => _grupos.AddMemberAsync(id, CurrentUserId, request, cancellationToken);

    [HttpDelete("{id:int}/miembros/{usuarioId:int}")]
    public Task<MessageResponse> RemoveMember(int id, int usuarioId, CancellationToken cancellationToken)
        => _grupos.RemoveMemberAsync(id, CurrentUserId, usuarioId, cancellationToken);

    [HttpDelete("{id:int}")]
    public Task<MessageResponse> Delete(int id, CancellationToken cancellationToken)
        => _grupos.DeleteAsync(id, CurrentUserId, cancellationToken);
}
