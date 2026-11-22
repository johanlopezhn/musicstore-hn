using Moq;
using MusicStore.Application.Common.Interfaces;
using MusicStore.Application.Common.Interfaces.Repositories;
using MusicStore.Application.Common.Models;
using MusicStore.Application.Services;
using MusicStore.Domain.Entities;

namespace MusicStore.Tests;

public class PerfilServiceTests
{
    [Fact]
    public async Task UpdateAsync_GuardaCarreraYLaDevuelveEnElDto()
    {
        var usuario = new Usuario { Id = 7, Nombre = "Demo", Email = "demo@test.hn" };
        var usuarios = new Mock<IUsuarioRepository>();
        usuarios.Setup(x => x.GetByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(usuario);

        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(x => x.Usuarios).Returns(usuarios.Object);

        var service = new PerfilService(uow.Object, new Mock<IFileStorage>().Object);

        var dto = await service.UpdateAsync(7, new UpdatePerfilRequest
        {
            Nombre = "Demo Actualizado",
            Carrera = "  Ingeniería en Sistemas  ",
            Descripcion = "  Productor  "
        }, CancellationToken.None);

        Assert.Equal("Ingeniería en Sistemas", usuario.Carrera);
        Assert.Equal("Ingeniería en Sistemas", dto.Carrera);
        Assert.Equal("Productor", dto.Descripcion);
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
