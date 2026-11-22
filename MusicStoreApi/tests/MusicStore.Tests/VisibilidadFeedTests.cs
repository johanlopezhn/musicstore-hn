using Microsoft.EntityFrameworkCore;
using Moq;
using MusicStore.Application.Common.Exceptions;
using MusicStore.Application.Common.Interfaces;
using MusicStore.Application.Services;
using MusicStore.Domain.Entities;
using MusicStore.Infrastructure.Persistence.Repositories;

namespace MusicStore.Tests;

public class VisibilidadFeedTests
{
    private static Usuario CrearUsuario(string email) => new()
    {
        Nombre = "Prueba",
        Email = email,
        PasswordHash = "x",
        PasswordSalt = "x",
        Verificado = true
    };

    private static Multimedia CrearContenido(int autorId, string visibilidad = "Privado") => new()
    {
        Titulo = "Cancion",
        Tipo = "Audio",
        Visibilidad = visibilidad,
        AutorId = autorId,
        FileName = "cancion.mp3",
        Mime = "audio/mpeg",
        FechaSubida = DateTime.UtcNow
    };

    [Fact]
    public async Task UpdateVisibilidadAsync_OtroUsuario_DeniegaCon403()
    {
        using var db = new TestDb();
        var autor = CrearUsuario("autor@test.hn");
        var otro = CrearUsuario("otro@test.hn");
        db.Db.Usuarios.AddRange(autor, otro);
        await db.Db.SaveChangesAsync();
        var contenido = CrearContenido(autor.Id);
        db.Db.Multimedia.Add(contenido);
        await db.Db.SaveChangesAsync();
        var service = new MultimediaService(new UnitOfWork(db.Db), new Mock<IFileStorage>().Object, new Mock<IPushNotifier>().Object);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.UpdateVisibilidadAsync(
            contenido.Id, otro.Id, "Grupo", 1, CancellationToken.None));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task UpdateVisibilidadAsync_GrupoYPasajeAPrivado_ActualizaGrupoId()
    {
        using var db = new TestDb();
        var autor = CrearUsuario("autor@test.hn");
        db.Db.Usuarios.Add(autor);
        await db.Db.SaveChangesAsync();
        var grupo = new Grupo { Nombre = "Favoritos", PropietarioId = autor.Id };
        grupo.Miembros.Add(new GrupoMiembro { UsuarioId = autor.Id });
        db.Db.Grupos.Add(grupo);
        var contenido = CrearContenido(autor.Id);
        db.Db.Multimedia.Add(contenido);
        await db.Db.SaveChangesAsync();
        var service = new MultimediaService(new UnitOfWork(db.Db), new Mock<IFileStorage>().Object, new Mock<IPushNotifier>().Object);

        var compartido = await service.UpdateVisibilidadAsync(
            contenido.Id, autor.Id, "Grupo", grupo.Id, CancellationToken.None);
        var privado = await service.UpdateVisibilidadAsync(
            contenido.Id, autor.Id, "Privado", grupo.Id, CancellationToken.None);

        Assert.Equal("Grupo", compartido.Visibilidad);
        Assert.Equal(grupo.Id, compartido.GrupoId);
        Assert.Equal("Privado", privado.Visibilidad);
        Assert.Null(privado.GrupoId);
    }

    [Fact]
    public async Task FeedService_FiltroGrupoDeOtroUsuario_DeniegaCon403()
    {
        using var db = new TestDb();
        var usuario = CrearUsuario("user@test.hn");
        var otro = CrearUsuario("otro@test.hn");
        db.Db.Usuarios.AddRange(usuario, otro);
        await db.Db.SaveChangesAsync();
        var grupo = new Grupo { Nombre = "Cerrado", PropietarioId = otro.Id };
        grupo.Miembros.Add(new GrupoMiembro { UsuarioId = otro.Id });
        db.Db.Grupos.Add(grupo);
        await db.Db.SaveChangesAsync();
        var service = new FeedService(new UnitOfWork(db.Db));

        var ex = await Assert.ThrowsAsync<AppException>(
            () => service.GetAsync(usuario.Id, 1, 20, grupo.Id, CancellationToken.None));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task FeedService_FiltroGrupo_DevuelveSoloContenidoDelGrupo()
    {
        using var db = new TestDb();
        var usuario = CrearUsuario("user@test.hn");
        db.Db.Usuarios.Add(usuario);
        await db.Db.SaveChangesAsync();
        var grupo = new Grupo { Nombre = "Favoritos", PropietarioId = usuario.Id };
        grupo.Miembros.Add(new GrupoMiembro { UsuarioId = usuario.Id });
        db.Db.Grupos.Add(grupo);
        await db.Db.SaveChangesAsync();
        db.Db.Multimedia.AddRange(
            CrearContenido(usuario.Id),
            new Multimedia
            {
                Titulo = "Compartida",
                Tipo = "Audio",
                Visibilidad = "Grupo",
                GrupoId = grupo.Id,
                AutorId = usuario.Id,
                FileName = "compartida.mp3",
                Mime = "audio/mpeg",
                FechaSubida = DateTime.UtcNow
            });
        await db.Db.SaveChangesAsync();
        var service = new FeedService(new UnitOfWork(db.Db));

        var resultado = await service.GetAsync(usuario.Id, 1, 20, grupo.Id, CancellationToken.None);

        Assert.Equal(1, resultado.Total);
        Assert.Single(resultado.Items);
        Assert.Equal("Compartida", resultado.Items[0].Titulo);
    }
}
