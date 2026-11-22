using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MusicStore.Application.Common.Models;
using MusicStore.Application.Services;

namespace MusicStore.Api.Controllers;

[Authorize(Roles = "Administrador")]
[Route("api/admin")]
public class AdminController : ApiControllerBase
{
    private readonly AdminService _admin;

    public AdminController(AdminService admin)
    {
        _admin = admin;
    }

    [HttpGet("resumen")]
    public Task<AdminResumenDto> Resumen(CancellationToken cancellationToken)
        => _admin.GetResumenAsync(cancellationToken);

    [HttpGet("reportes")]
    public Task<List<ReporteDto>> Reportes(CancellationToken cancellationToken)
        => _admin.GetReportesPendientesAsync(cancellationToken);

    [HttpDelete("multimedia/{id:int}")]
    public Task<MessageResponse> EliminarContenido(int id, CancellationToken cancellationToken)
        => _admin.EliminarContenidoAsync(id, cancellationToken);

    [HttpPost("reportes/{id:int}/resolver")]
    public Task<MessageResponse> ResolverReporte(int id, CancellationToken cancellationToken)
        => _admin.ResolverReporteAsync(id, cancellationToken);
}
