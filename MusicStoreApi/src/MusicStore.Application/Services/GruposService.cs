using MusicStore.Application.Common.Exceptions;
using MusicStore.Application.Common.Interfaces;
using MusicStore.Application.Common.Interfaces.Repositories;
using MusicStore.Application.Common.Models;
using MusicStore.Domain.Entities;

namespace MusicStore.Application.Services;

public class GruposService
{
    private readonly IUnitOfWork _uow;

    public GruposService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<List<GrupoDto>> ListAsync(int userId, CancellationToken cancellationToken)
    {
        var grupos = await _uow.Grupos.ListForUserAsync(userId, cancellationToken);
        return grupos.Select(g => g.ToDto()).ToList();
    }

    public async Task<GrupoDetalleDto> CreateAsync(int userId, CrearGrupoRequest request, CancellationToken cancellationToken)
    {
        var nombre = (request.Nombre ?? string.Empty).Trim();
        if (nombre.Length < 2)
            throw AppException.BadRequest("El nombre del grupo es obligatorio");

        var grupo = new Grupo
        {
            Nombre = nombre,
            Descripcion = string.IsNullOrWhiteSpace(request.Descripcion) ? null : request.Descripcion.Trim(),
            PropietarioId = userId
        };
        grupo.Miembros.Add(new GrupoMiembro { UsuarioId = userId });

        _uow.Grupos.Add(grupo);
        await _uow.SaveChangesAsync(cancellationToken);

        var creado = await _uow.Grupos.GetDetalleAsync(grupo.Id, cancellationToken)
            ?? throw AppException.NotFound("Grupo no encontrado");
        return creado.ToDetalleDto();
    }

    public async Task<GrupoDetalleDto> GetAsync(int grupoId, int userId, CancellationToken cancellationToken)
    {
        var grupo = await _uow.Grupos.GetDetalleAsync(grupoId, cancellationToken)
            ?? throw AppException.NotFound("Grupo no encontrado");

        EnsureMember(grupo, userId);
        return grupo.ToDetalleDto();
    }

    public async Task<MessageResponse> AddMemberAsync(int grupoId, int userId, AgregarMiembroRequest request, CancellationToken cancellationToken)
    {
        var grupo = await _uow.Grupos.GetWithMiembrosAsync(grupoId, cancellationToken)
            ?? throw AppException.NotFound("Grupo no encontrado");

        if (grupo.PropietarioId != userId)
            throw AppException.Forbidden("Solo el propietario puede agregar miembros");

        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (email.Length < 5)
            throw AppException.BadRequest("Correo inválido");

        var usuario = await _uow.Usuarios.GetByEmailAsync(email, cancellationToken)
            ?? throw AppException.NotFound("No existe un usuario con ese correo");

        if (grupo.Miembros.Any(m => m.UsuarioId == usuario.Id))
            throw AppException.Conflict("El usuario ya pertenece al grupo");

        _uow.Miembros.Add(new GrupoMiembro { GrupoId = grupoId, UsuarioId = usuario.Id });
        await _uow.SaveChangesAsync(cancellationToken);
        return new MessageResponse { Message = $"{usuario.Nombre} se unió al grupo" };
    }

    public async Task<MessageResponse> RemoveMemberAsync(int grupoId, int userId, int miembroId, CancellationToken cancellationToken)
    {
        var grupo = await _uow.Grupos.GetByIdAsync(grupoId, cancellationToken)
            ?? throw AppException.NotFound("Grupo no encontrado");

        if (grupo.PropietarioId != userId)
            throw AppException.Forbidden("Solo el propietario puede quitar miembros");
        if (miembroId == grupo.PropietarioId)
            throw AppException.BadRequest("El propietario no puede salir de su propio grupo");

        var miembro = await _uow.Miembros.GetAsync(grupoId, miembroId, cancellationToken)
            ?? throw AppException.NotFound("El usuario no pertenece al grupo");

        _uow.Miembros.Remove(miembro);
        await _uow.SaveChangesAsync(cancellationToken);
        return new MessageResponse { Message = "Miembro eliminado del grupo" };
    }

    public async Task<MessageResponse> DeleteAsync(int grupoId, int userId, CancellationToken cancellationToken)
    {
        var grupo = await _uow.Grupos.GetByIdAsync(grupoId, cancellationToken)
            ?? throw AppException.NotFound("Grupo no encontrado");

        if (grupo.PropietarioId != userId)
            throw AppException.Forbidden("Solo el propietario puede eliminar el grupo");

        var contenidos = await _uow.Multimedia.GetByGrupoAsync(grupoId, cancellationToken);
        foreach (var contenido in contenidos)
        {
            contenido.GrupoId = null;
            contenido.Visibilidad = "Privado";
        }

        _uow.Grupos.Remove(grupo);
        await _uow.SaveChangesAsync(cancellationToken);
        return new MessageResponse { Message = "Grupo eliminado" };
    }

    private static void EnsureMember(Grupo grupo, int userId)
    {
        if (grupo.PropietarioId == userId) return;
        if (grupo.Miembros.Any(m => m.UsuarioId == userId)) return;
        throw AppException.Forbidden("No perteneces a este grupo");
    }
}
