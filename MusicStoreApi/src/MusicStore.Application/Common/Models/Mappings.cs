using MusicStore.Domain.Entities;

namespace MusicStore.Application.Common.Models;

public static class Mappings
{
    public static UsuarioDto ToDto(this Usuario usuario) => new()
    {
        Id = usuario.Id,
        Nombre = usuario.Nombre,
        Email = usuario.Email,
        Rol = usuario.Rol,
        Descripcion = usuario.Descripcion,
        Carrera = usuario.Carrera,
        TieneFoto = !string.IsNullOrWhiteSpace(usuario.FotoFileName),
        Verificado = usuario.Verificado
    };

    public static MultimediaDto ToDto(this Multimedia multimedia) => new()
    {
        Id = multimedia.Id,
        Titulo = multimedia.Titulo,
        Tipo = multimedia.Tipo,
        Visibilidad = multimedia.Visibilidad,
        GrupoId = multimedia.GrupoId,
        AutorId = multimedia.AutorId,
        AutorNombre = multimedia.Autor?.Nombre ?? string.Empty,
        FechaSubida = multimedia.FechaSubida.ToString("o"),
        Genero = multimedia.Genero,
        Etiquetas = multimedia.Etiquetas,
        TieneMiniatura = !string.IsNullOrWhiteSpace(multimedia.ThumbnailFileName),
        Latitud = multimedia.Latitud,
        Longitud = multimedia.Longitud
    };

    public static ReporteDto ToDto(this Reporte reporte) => new()
    {
        Id = reporte.Id,
        MultimediaId = reporte.MultimediaId,
        Titulo = reporte.Multimedia?.Titulo ?? string.Empty,
        ReportadoPor = reporte.ReportadoPor?.Nombre ?? string.Empty,
        Motivo = reporte.Motivo,
        Fecha = reporte.Fecha.ToString("o")
    };

    public static GrupoDto ToDto(this Grupo grupo) => new()
    {
        Id = grupo.Id,
        Nombre = grupo.Nombre,
        Descripcion = grupo.Descripcion,
        PropietarioId = grupo.PropietarioId,
        TotalMiembros = grupo.Miembros?.Count ?? 0
    };

    public static MiembroDto ToDto(this GrupoMiembro miembro) => new()
    {
        UsuarioId = miembro.UsuarioId,
        Nombre = miembro.Usuario?.Nombre ?? string.Empty,
        Email = miembro.Usuario?.Email ?? string.Empty,
        FechaUnion = miembro.FechaUnion.ToString("o")
    };

    public static GrupoDetalleDto ToDetalleDto(this Grupo grupo) => new()
    {
        Id = grupo.Id,
        Nombre = grupo.Nombre,
        Descripcion = grupo.Descripcion,
        PropietarioId = grupo.PropietarioId,
        Miembros = grupo.Miembros
            .OrderBy(m => m.FechaUnion)
            .Select(m => m.ToDto())
            .ToList()
    };
}
