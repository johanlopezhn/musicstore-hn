using MusicStore.Application.Common.Exceptions;
using MusicStore.Application.Common.Interfaces;
using MusicStore.Application.Common.Interfaces.Repositories;
using MusicStore.Application.Common.Models;

namespace MusicStore.Application.Services;

public class PerfilService
{
    private readonly IUnitOfWork _uow;
    private readonly IFileStorage _storage;

    public PerfilService(IUnitOfWork uow, IFileStorage storage)
    {
        _uow = uow;
        _storage = storage;
    }

    public async Task<UsuarioDto> GetAsync(int userId, CancellationToken cancellationToken)
    {
        var usuario = await _uow.Usuarios.GetByIdAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("Usuario no encontrado");
        return usuario.ToDto();
    }

    public async Task<UsuarioDto> UpdateAsync(int userId, UpdatePerfilRequest request, CancellationToken cancellationToken)
    {
        var usuario = await _uow.Usuarios.GetByIdAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("Usuario no encontrado");

        var nombre = (request.Nombre ?? string.Empty).Trim();
        if (nombre.Length < 2)
            throw AppException.BadRequest("El nombre debe tener al menos 2 caracteres");

        usuario.Nombre = nombre;
        usuario.Descripcion = string.IsNullOrWhiteSpace(request.Descripcion) ? null : request.Descripcion.Trim();
        usuario.Carrera = string.IsNullOrWhiteSpace(request.Carrera) ? null : request.Carrera.Trim();
        await _uow.SaveChangesAsync(cancellationToken);
        return usuario.ToDto();
    }

    public async Task<UsuarioDto> CambiarFotoAsync(int userId, Stream content, string originalFileName, CancellationToken cancellationToken)
    {
        var usuario = await _uow.Usuarios.GetByIdAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("Usuario no encontrado");

        var anterior = usuario.FotoFileName;
        var archivo = await _storage.SaveAvatarAsync(userId, content, originalFileName, cancellationToken);
        usuario.FotoFileName = archivo;
        await _uow.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(anterior)) _storage.Delete(anterior);
        return usuario.ToDto();
    }

    public async Task<MessageResponse> UpdateFcmTokenAsync(int userId, FcmTokenRequest request, CancellationToken cancellationToken)
    {
        var usuario = await _uow.Usuarios.GetByIdAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("Usuario no encontrado");

        usuario.FcmToken = string.IsNullOrWhiteSpace(request.FcmToken) ? null : request.FcmToken.Trim();
        await _uow.SaveChangesAsync(cancellationToken);
        return new MessageResponse { Message = "Token de notificaciones actualizado" };
    }

    public async Task<(string Path, string FileName, bool Exists)> GetFotoAsync(int usuarioId, CancellationToken cancellationToken)
    {
        var foto = await _uow.Usuarios.GetFotoFileNameAsync(usuarioId, cancellationToken);

        if (string.IsNullOrWhiteSpace(foto)) return (string.Empty, string.Empty, false);
        return (_storage.GetPath(foto), foto, _storage.Exists(foto));
    }
}
