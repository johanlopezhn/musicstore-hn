using MusicStore.Application.Common.Exceptions;
using MusicStore.Application.Common.Interfaces;
using MusicStore.Application.Common.Interfaces.Repositories;
using MusicStore.Application.Common.Models;
using MusicStore.Domain.Entities;

namespace MusicStore.Application.Services;

public class MultimediaService
{
    private static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3", ".m4a", ".aac", ".wav", ".ogg", ".opus", ".flac"
    };

    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mov", ".mkv", ".webm", ".avi", ".3gp"
    };

    private readonly IUnitOfWork _uow;
    private readonly IFileStorage _storage;
    private readonly IPushNotifier _push;

    public MultimediaService(IUnitOfWork uow, IFileStorage storage, IPushNotifier push)
    {
        _uow = uow;
        _storage = storage;
        _push = push;
    }

    public async Task<MultimediaDto> UploadAsync(
        int userId,
        Stream content,
        string originalFileName,
        string? contentType,
        string? titulo,
        string? visibilidad,
        int? grupoId,
        CancellationToken cancellationToken,
        string? genero = null,
        string? etiquetas = null,
        Stream? miniatura = null,
        string? miniaturaFileName = null,
        double? latitud = null,
        double? longitud = null)
    {
        var extension = Path.GetExtension(originalFileName ?? string.Empty).ToLowerInvariant();
        var tipo = AudioExtensions.Contains(extension) ? "Audio"
            : VideoExtensions.Contains(extension) ? "Video"
            : null;

        if (tipo is null)
            throw AppException.BadRequest("Formato no permitido. Usa MP3, M4A, AAC, WAV, OGG, MP4, MOV, MKV o WEBM");

        var vis = string.Equals(visibilidad, "Grupo", StringComparison.OrdinalIgnoreCase) ? "Grupo" : "Privado";
        if (vis == "Grupo")
        {
            if (grupoId is null)
                throw AppException.BadRequest("Debes elegir un grupo");

            if (!await _uow.Grupos.IsMemberOrOwnerAsync(grupoId.Value, userId, cancellationToken))
                throw AppException.Forbidden("No perteneces a ese grupo");
        }
        else
        {
            grupoId = null;
        }

        var nombre = string.IsNullOrWhiteSpace(titulo)
            ? Path.GetFileNameWithoutExtension(originalFileName)
            : titulo.Trim();
        if (string.IsNullOrWhiteSpace(nombre)) nombre = "Sin título";
        if (nombre.Length > 200) nombre = nombre[..200];

        var mime = string.IsNullOrWhiteSpace(contentType) ? GuessMime(extension) : contentType;
        var fileName = await _storage.SaveMediaAsync(content, originalFileName ?? string.Empty, cancellationToken);
        string? thumbnailFileName = null;
        if (miniatura is not null)
            thumbnailFileName = await _storage.SaveThumbnailAsync(
                miniatura, miniaturaFileName ?? "thumb.jpg", cancellationToken);

        var multimedia = new Multimedia
        {
            Titulo = nombre,
            Tipo = tipo,
            Visibilidad = vis,
            AutorId = userId,
            GrupoId = grupoId,
            FileName = fileName,
            Mime = mime,
            FechaSubida = DateTime.UtcNow,
            Genero = Normalizar(genero, 60),
            Etiquetas = Normalizar(etiquetas, 300),
            ThumbnailFileName = thumbnailFileName,
            Latitud = NormalizarCoordenada(latitud, 90),
            Longitud = NormalizarCoordenada(longitud, 180)
        };

        _uow.Multimedia.Add(multimedia);
        await _uow.SaveChangesAsync(cancellationToken);

        if (vis == "Grupo" && grupoId is not null)
            await _push.NotifyNewGroupContentAsync(grupoId.Value, userId, multimedia.Id, nombre, cancellationToken);

        var creado = await _uow.Multimedia.GetWithAutorAsync(multimedia.Id, cancellationToken)
            ?? throw AppException.NotFound("Contenido no encontrado");
        return creado.ToDto();
    }

    public async Task<MultimediaDto> UpdateVisibilidadAsync(
        int multimediaId,
        int userId,
        string? visibilidad,
        int? grupoId,
        CancellationToken cancellationToken)
    {
        var multimedia = await _uow.Multimedia.GetWithAutorAsync(multimediaId, cancellationToken)
            ?? throw AppException.NotFound("Contenido no encontrado");

        if (multimedia.AutorId != userId)
            throw AppException.Forbidden("Solo el autor puede cambiar la visibilidad");

        var vis = string.Equals(visibilidad, "Grupo", StringComparison.OrdinalIgnoreCase) ? "Grupo" : "Privado";
        if (vis == "Grupo")
        {
            if (grupoId is null)
                throw AppException.BadRequest("Debes elegir un grupo");

            if (!await _uow.Grupos.IsMemberOrOwnerAsync(grupoId.Value, userId, cancellationToken))
                throw AppException.Forbidden("No perteneces a ese grupo");
        }
        else
        {
            grupoId = null;
        }

        multimedia.Visibilidad = vis;
        multimedia.GrupoId = grupoId;
        await _uow.SaveChangesAsync(cancellationToken);

        return multimedia.ToDto();
    }

    public async Task<MessageResponse> ReportarAsync(
        int multimediaId,
        int userId,
        string? motivo,
        CancellationToken cancellationToken)
    {
        var contenido = await _uow.Multimedia.GetByIdAsync(multimediaId, cancellationToken)
            ?? throw AppException.NotFound("Contenido no encontrado");

        var texto = (motivo ?? string.Empty).Trim();
        if (texto.Length < 5)
            throw AppException.BadRequest("Indica el motivo del reporte");
        if (texto.Length > 500) texto = texto[..500];

        _uow.Reportes.Add(new Reporte
        {
            MultimediaId = contenido.Id,
            ReportadoPorId = userId,
            Motivo = texto
        });
        await _uow.SaveChangesAsync(cancellationToken);

        return new MessageResponse { Message = "Contenido reportado. El equipo de moderación lo revisará." };
    }

    public async Task<MessageResponse> DeleteAsync(int multimediaId, int userId, CancellationToken cancellationToken)
    {
        var multimedia = await _uow.Multimedia.GetByIdAsync(multimediaId, cancellationToken)
            ?? throw AppException.NotFound("Contenido no encontrado");

        var esAdmin = await _uow.Usuarios.IsAdminAsync(userId, cancellationToken);
        if (multimedia.AutorId != userId && !esAdmin)
            throw AppException.Forbidden("Solo el autor puede eliminar este contenido");

        var fileName = multimedia.FileName;
        var thumbnail = multimedia.ThumbnailFileName;
        _uow.Multimedia.Remove(multimedia);
        await _uow.SaveChangesAsync(cancellationToken);
        _storage.Delete(fileName);
        if (!string.IsNullOrWhiteSpace(thumbnail)) _storage.Delete(thumbnail);

        return new MessageResponse { Message = "Contenido eliminado" };
    }

    public async Task<string> GetThumbnailPathAsync(int multimediaId, int userId, CancellationToken cancellationToken)
    {
        var multimedia = await _uow.Multimedia.GetByIdNoTrackingAsync(multimediaId, cancellationToken)
            ?? throw AppException.NotFound("Contenido no encontrado");
        if (string.IsNullOrWhiteSpace(multimedia.ThumbnailFileName))
            throw AppException.NotFound("Este contenido no tiene miniatura");

        await EnsureAccessAsync(multimedia, userId, cancellationToken);
        if (!_storage.Exists(multimedia.ThumbnailFileName))
            throw AppException.NotFound("La miniatura ya no existe");

        return _storage.GetPath(multimedia.ThumbnailFileName);
    }

    public async Task<(string Path, string Mime)> GetStreamAsync(int multimediaId, int userId, CancellationToken cancellationToken)
    {
        var multimedia = await _uow.Multimedia.GetByIdNoTrackingAsync(multimediaId, cancellationToken)
            ?? throw AppException.NotFound("Contenido no encontrado");

        await EnsureAccessAsync(multimedia, userId, cancellationToken);
        if (!_storage.Exists(multimedia.FileName))
            throw AppException.NotFound("El archivo ya no existe");

        return (_storage.GetPath(multimedia.FileName), multimedia.Mime);
    }

    private async Task EnsureAccessAsync(Multimedia multimedia, int userId, CancellationToken cancellationToken)
    {
        if (multimedia.AutorId == userId || await _uow.Usuarios.IsAdminAsync(userId, cancellationToken)) return;
        if (multimedia.Visibilidad != "Grupo" || multimedia.GrupoId is null)
            throw AppException.Forbidden("No tienes permiso para reproducir este contenido");
        if (!await _uow.Grupos.IsMemberOrOwnerAsync(multimedia.GrupoId.Value, userId, cancellationToken))
            throw AppException.Forbidden("No tienes permiso para reproducir este contenido");
    }

    private static string? Normalizar(string? valor, int max)
    {
        var texto = (valor ?? string.Empty).Trim();
        if (texto.Length == 0) return null;
        return texto.Length > max ? texto[..max] : texto;
    }

    private static double? NormalizarCoordenada(double? valor, int limite)
    {
        if (valor is null || double.IsNaN(valor.Value) || Math.Abs(valor.Value) > limite) return null;
        return Math.Round(valor.Value, 3);
    }

    private static string GuessMime(string extension) => extension switch
    {
        ".mp3" => "audio/mpeg",
        ".m4a" => "audio/mp4",
        ".aac" => "audio/aac",
        ".wav" => "audio/wav",
        ".ogg" or ".opus" => "audio/ogg",
        ".flac" => "audio/flac",
        ".mp4" => "video/mp4",
        ".mov" => "video/quicktime",
        ".webm" => "video/webm",
        ".mkv" => "video/x-matroska",
        ".avi" => "video/x-msvideo",
        ".3gp" => "video/3gpp",
        _ => "application/octet-stream"
    };
}
