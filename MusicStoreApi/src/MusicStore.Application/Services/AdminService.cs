using MusicStore.Application.Common.Exceptions;
using MusicStore.Application.Common.Interfaces;
using MusicStore.Application.Common.Interfaces.Repositories;
using MusicStore.Application.Common.Models;

namespace MusicStore.Application.Services;

public class AdminService
{
    private readonly IUnitOfWork _uow;
    private readonly IFileStorage _storage;

    public AdminService(IUnitOfWork uow, IFileStorage storage)
    {
        _uow = uow;
        _storage = storage;
    }

    public async Task<AdminResumenDto> GetResumenAsync(CancellationToken cancellationToken)
    {
        return new AdminResumenDto
        {
            TotalUsuarios = await _uow.Usuarios.CountAsync(cancellationToken),
            TotalGrupos = await _uow.Grupos.CountAsync(cancellationToken),
            TotalMultimedia = await _uow.Multimedia.CountAsync(cancellationToken)
        };
    }

    public async Task<List<ReporteDto>> GetReportesPendientesAsync(CancellationToken cancellationToken)
    {
        var reportes = await _uow.Reportes.ListPendientesAsync(cancellationToken);
        return reportes.Select(r => r.ToDto()).ToList();
    }

    public async Task<MessageResponse> EliminarContenidoAsync(int multimediaId, CancellationToken cancellationToken)
    {
        var contenido = await _uow.Multimedia.GetByIdAsync(multimediaId, cancellationToken)
            ?? throw AppException.NotFound("Contenido no encontrado");

        var fileName = contenido.FileName;
        _uow.Multimedia.Remove(contenido);
        await _uow.SaveChangesAsync(cancellationToken);
        _storage.Delete(fileName);

        return new MessageResponse { Message = "Contenido eliminado por el administrador" };
    }

    public async Task<MessageResponse> ResolverReporteAsync(int reporteId, CancellationToken cancellationToken)
    {
        var reporte = await _uow.Reportes.GetByIdAsync(reporteId, cancellationToken)
            ?? throw AppException.NotFound("Reporte no encontrado");

        var multimediaId = reporte.MultimediaId;
        reporte.Resuelto = true;
        await _uow.SaveChangesAsync(cancellationToken);

        return await EliminarContenidoAsync(multimediaId, cancellationToken);
    }
}
