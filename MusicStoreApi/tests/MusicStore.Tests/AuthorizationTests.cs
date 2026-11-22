using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Moq;
using MusicStore.Api.Controllers;
using MusicStore.Application.Common.Exceptions;
using MusicStore.Application.Common.Interfaces;
using MusicStore.Application.Services;
using MusicStore.Domain.Entities;
using MusicStore.Infrastructure.Persistence.Repositories;

namespace MusicStore.Tests;

public class AuthorizationTests
{
    [Fact]
    public void AdminController_Resumen_RequiereRolAdministrador()
    {
        var metodo = typeof(AdminController).GetMethod(nameof(AdminController.Resumen));
        Assert.NotNull(metodo);

        var atributo = typeof(AdminController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .SingleOrDefault();

        Assert.NotNull(atributo);
        Assert.Equal("Administrador", atributo!.Roles);
    }

    [Fact]
    public async Task GetStreamAsync_ContenidoPrivadoDeOtroUsuario_DeniegaCon403()
    {
        using var db = new TestDb();
        var autor = new Usuario
        {
            Nombre = "Autor", Email = "autor@test.hn", PasswordHash = "x", PasswordSalt = "x", Verificado = true
        };
        var otro = new Usuario
        {
            Nombre = "Otro", Email = "otro@test.hn", PasswordHash = "x", PasswordSalt = "x", Verificado = true
        };
        db.Db.Usuarios.AddRange(autor, otro);
        await db.Db.SaveChangesAsync();

        var contenido = new Multimedia
        {
            Titulo = "Privado",
            Tipo = "Audio",
            Visibilidad = "Privado",
            AutorId = autor.Id,
            FileName = "privado.mp3",
            Mime = "audio/mpeg",
            FechaSubida = DateTime.UtcNow
        };
        db.Db.Multimedia.Add(contenido);
        await db.Db.SaveChangesAsync();

        var storage = new Mock<IFileStorage>();
        var service = new MultimediaService(new UnitOfWork(db.Db), storage.Object, new Mock<IPushNotifier>().Object);

        var ex = await Assert.ThrowsAsync<AppException>(
            () => service.GetStreamAsync(contenido.Id, otro.Id, CancellationToken.None));

        Assert.Equal(403, ex.StatusCode);
        storage.Verify(x => x.Exists(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task AdminService_GetResumenAsync_DevuelveConteos()
    {
        using var db = new TestDb();
        db.Db.Usuarios.Add(new Usuario
        {
            Nombre = "Admin",
            Email = "admin@test.hn",
            PasswordHash = "x",
            PasswordSalt = "x",
            Rol = "Administrador",
            Verificado = true
        });
        await db.Db.SaveChangesAsync();
        var service = new AdminService(new UnitOfWork(db.Db), new Mock<IFileStorage>().Object);

        var resumen = await service.GetResumenAsync(CancellationToken.None);

        Assert.Equal(1, resumen.TotalUsuarios);
        Assert.Equal(0, resumen.TotalGrupos);
        Assert.Equal(0, resumen.TotalMultimedia);
    }
}
