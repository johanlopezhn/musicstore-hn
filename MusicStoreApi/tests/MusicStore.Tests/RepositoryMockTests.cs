using Moq;
using MusicStore.Application.Common.Exceptions;
using MusicStore.Application.Common.Interfaces;
using MusicStore.Application.Common.Interfaces.Repositories;
using MusicStore.Application.Common.Models;
using MusicStore.Application.Services;
using MusicStore.Domain.Entities;
using MusicStore.Infrastructure.Security;

namespace MusicStore.Tests;

/// <summary>Pruebas de casos de uso usando dobles (mocks) de los repositorios.</summary>
public class RepositoryMockTests
{
    private static (Mock<IUnitOfWork> Uow,
        Mock<IUsuarioRepository> Usuarios,
        Mock<IGrupoRepository> Grupos,
        Mock<IMultimediaRepository> Multimedia,
        Mock<IRefreshTokenRepository> RefreshTokens,
        Mock<IReporteRepository> Reportes) CrearUow()
    {
        var usuarios = new Mock<IUsuarioRepository>();
        var grupos = new Mock<IGrupoRepository>();
        var multimedia = new Mock<IMultimediaRepository>();
        var refreshTokens = new Mock<IRefreshTokenRepository>();
        var reportes = new Mock<IReporteRepository>();
        var uow = new Mock<IUnitOfWork>();

        uow.SetupGet(x => x.Usuarios).Returns(usuarios.Object);
        uow.SetupGet(x => x.Grupos).Returns(grupos.Object);
        uow.SetupGet(x => x.Multimedia).Returns(multimedia.Object);
        uow.SetupGet(x => x.RefreshTokens).Returns(refreshTokens.Object);
        uow.SetupGet(x => x.Reportes).Returns(reportes.Object);

        return (uow, usuarios, grupos, multimedia, refreshTokens, reportes);
    }

    private static AuthService CrearAuth(Mock<IUnitOfWork> uow, IEmailSender email)
    {
        var tokens = new Mock<ITokenService>();
        tokens.SetupGet(x => x.AccessTokenMinutes).Returns(30);
        return new AuthService(uow.Object, new PasswordHasher(), tokens.Object, email);
    }

    private static string CodigoAlmacenado(string codigo, string proposito)
    {
        var hasher = new PasswordHasher();
        var (hash, salt) = hasher.Hash(codigo);
        return $"{hash}|{salt}|{DateTime.UtcNow.AddMinutes(5).Ticks}|{proposito}";
    }

    [Fact]
    public async Task RegisterAsync_ConMockDeRepositorio_GuardaUsuarioYEnvíaCodigo()
    {
        var (uow, usuarios, _, _, _, _) = CrearUow();
        usuarios.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var correo = new FakeEmailSender();

        var respuesta = await CrearAuth(uow, correo).RegisterAsync(
            new RegisterRequest { Nombre = "Prueba", Email = "mock@test.hn", Password = "Password123" },
            CancellationToken.None);

        usuarios.Verify(x => x.Add(It.Is<Usuario>(u => u.Email == "mock@test.hn" && !u.Verificado)), Times.Once);
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.Matches("^[0-9]{6}$", correo.UltimoCodigo!);
        Assert.DoesNotContain(correo.UltimoCodigo!, respuesta.Message);
    }

    [Fact]
    public async Task VerifyEmailAsync_ConMock_CodigoIncorrectoNoGuarda()
    {
        var (uow, usuarios, _, _, _, _) = CrearUow();
        usuarios.Setup(x => x.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Usuario
            {
                Id = 1,
                Email = "mock@test.hn",
                CodigoVerificacion = CodigoAlmacenado("123456", "verify")
            });

        var ex = await Assert.ThrowsAsync<AppException>(() => CrearAuth(uow, new FakeEmailSender()).VerifyEmailAsync(
            new VerifyEmailRequest { Email = "mock@test.hn", Codigo = "999999" }, CancellationToken.None));

        Assert.Equal(400, ex.StatusCode);
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ForgotPasswordAsync_ConMock_EnvíaClaveTemporalYRevocaTokens()
    {
        var (uow, usuarios, _, _, refresh, _) = CrearUow();
        var usuario = new Usuario
        {
            Id = 1, Email = "mock@test.hn", Verificado = true,
            PasswordHash = "x", PasswordSalt = "x"
        };
        var token = new RefreshToken { Token = "activo", UsuarioId = 1, Expira = DateTime.UtcNow.AddDays(1) };
        usuarios.Setup(x => x.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
        refresh.Setup(x => x.GetActiveByUserAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { token });
        var correo = new FakeEmailSender();

        await CrearAuth(uow, correo).ForgotPasswordAsync(
            new EmailRequest { Email = "mock@test.hn" }, CancellationToken.None);

        Assert.Matches("^[A-Za-z0-9]{12}$", correo.UltimaClaveTemporal!);
        Assert.True(new PasswordHasher().Verify(correo.UltimaClaveTemporal!, usuario.PasswordHash, usuario.PasswordSalt));
        Assert.True(token.Revocado);
        Assert.Matches("^[0-9]{6}$", correo.UltimoCodigo!);
    }

    [Fact]
    public async Task ResetPasswordAsync_ConMock_CambiaHashYRevocaTokens()
    {
        var (uow, usuarios, _, _, refresh, _) = CrearUow();
        var usuario = new Usuario
        {
            Id = 1, Email = "mock@test.hn", Verificado = true,
            PasswordHash = "viejo", PasswordSalt = "viejo",
            CodigoVerificacion = CodigoAlmacenado("654321", "reset")
        };
        var token = new RefreshToken { Token = "activo", UsuarioId = 1, Expira = DateTime.UtcNow.AddDays(1) };
        usuarios.Setup(x => x.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
        refresh.Setup(x => x.GetActiveByUserAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { token });

        await CrearAuth(uow, new FakeEmailSender()).ResetPasswordAsync(
            new ResetPasswordRequest
            {
                Email = "mock@test.hn", Codigo = "654321", NuevaPassword = "Nueva12345"
            }, CancellationToken.None);

        Assert.True(token.Revocado);
        Assert.True(new PasswordHasher().Verify("Nueva12345", usuario.PasswordHash, usuario.PasswordSalt));
        Assert.Null(usuario.CodigoVerificacion);
    }

    [Fact]
    public async Task UploadAsync_ConMock_ContenidoDeGrupoDisparaPush()
    {
        var (uow, _, grupos, multimedia, _, _) = CrearUow();
        var storage = new Mock<IFileStorage>();
        var push = new Mock<IPushNotifier>();
        storage.Setup(x => x.SaveMediaAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("cancion.mp3");
        grupos.Setup(x => x.IsMemberOrOwnerAsync(10, 1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        multimedia.Setup(x => x.Add(It.IsAny<Multimedia>())).Callback<Multimedia>(m => m.Id = 7);
        multimedia.Setup(x => x.GetWithAutorAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => new Multimedia
            {
                Id = id, Titulo = "Cancion", Visibilidad = "Grupo", GrupoId = 10,
                Autor = new Usuario { Id = 1, Nombre = "Autor" }
            });

        var dto = await new MultimediaService(uow.Object, storage.Object, push.Object).UploadAsync(
            1, new MemoryStream(), "cancion.mp3", "audio/mpeg", "Cancion", "Grupo", 10, CancellationToken.None);

        Assert.Equal("Cancion", dto.Titulo);
        push.Verify(x => x.NotifyNewGroupContentAsync(10, 1, 7, "Cancion", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UploadAsync_ConMock_ContenidoPrivadoNoDisparaPush()
    {
        var (uow, _, _, multimedia, _, _) = CrearUow();
        var storage = new Mock<IFileStorage>();
        var push = new Mock<IPushNotifier>();
        storage.Setup(x => x.SaveMediaAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("privado.mp3");
        multimedia.Setup(x => x.Add(It.IsAny<Multimedia>())).Callback<Multimedia>(m => m.Id = 8);
        multimedia.Setup(x => x.GetWithAutorAsync(8, It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => new Multimedia
            {
                Id = id, Titulo = "Privado", Visibilidad = "Privado",
                Autor = new Usuario { Id = 1, Nombre = "Autor" }
            });

        await new MultimediaService(uow.Object, storage.Object, push.Object).UploadAsync(
            1, new MemoryStream(), "privado.mp3", "audio/mpeg", "Privado", "Privado", null, CancellationToken.None);

        push.Verify(x => x.NotifyNewGroupContentAsync(
            It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetStreamAsync_ConMock_ContenidoPrivadoAjenoDa403()
    {
        var (uow, usuarios, _, multimedia, _, _) = CrearUow();
        multimedia.Setup(x => x.GetByIdNoTrackingAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Multimedia
            {
                Id = 1, Titulo = "Privado", Visibilidad = "Privado", AutorId = 99,
                FileName = "privado.mp3", Mime = "audio/mpeg"
            });
        usuarios.Setup(x => x.IsAdminAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var storage = new Mock<IFileStorage>();

        var ex = await Assert.ThrowsAsync<AppException>(() => new MultimediaService(
            uow.Object, storage.Object, new Mock<IPushNotifier>().Object)
            .GetStreamAsync(1, 2, CancellationToken.None));

        Assert.Equal(403, ex.StatusCode);
        storage.Verify(x => x.Exists(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task FeedService_ConMock_GrupoAjenoDa403YNoConsultaContenido()
    {
        var (uow, _, grupos, multimedia, _, _) = CrearUow();
        grupos.Setup(x => x.IsMemberOrOwnerAsync(10, 2, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var ex = await Assert.ThrowsAsync<AppException>(() => new FeedService(uow.Object)
            .GetAsync(2, 1, 20, 10, CancellationToken.None));

        Assert.Equal(403, ex.StatusCode);
        multimedia.Verify(x => x.ListForFeedAsync(
            It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>(),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>()), Times.Never);
    }

    [Fact]
    public async Task FeedService_ConMock_DevuelveContenidoPaginadoDelRepositorio()
    {
        var (uow, _, grupos, multimedia, _, _) = CrearUow();
        grupos.Setup(x => x.IsMemberOrOwnerAsync(10, 1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        multimedia.Setup(x => x.CountForFeedAsync(1, 10, It.IsAny<CancellationToken>(),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>())).ReturnsAsync(1);
        multimedia.Setup(x => x.ListForFeedAsync(1, 10, 1, 20, It.IsAny<CancellationToken>(),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
            .ReturnsAsync(new List<Multimedia>
            {
                new() { Id = 3, Titulo = "Compartida", Autor = new Usuario { Nombre = "Autor" } }
            });

        var resultado = await new FeedService(uow.Object).GetAsync(1, 1, 20, 10, CancellationToken.None);

        Assert.Equal(1, resultado.Total);
        Assert.Single(resultado.Items);
        Assert.Equal("Autor", resultado.Items[0].AutorNombre);
    }

    [Fact]
    public async Task ReportarAsync_ConMock_GuardaReporteDelRepositorio()
    {
        var (uow, _, _, multimedia, _, reportes) = CrearUow();
        multimedia.Setup(x => x.GetByIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Multimedia { Id = 3, Titulo = "Reportada" });

        await new MultimediaService(uow.Object, new Mock<IFileStorage>().Object, new Mock<IPushNotifier>().Object)
            .ReportarAsync(3, 2, "Contenido inapropiado", CancellationToken.None);

        reportes.Verify(x => x.Add(It.Is<Reporte>(r =>
            r.MultimediaId == 3 && r.ReportadoPorId == 2 && r.Motivo == "Contenido inapropiado")), Times.Once);
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AdminService_ConMock_ResolverReporteEliminaContenidoYBorraArchivo()
    {
        var (uow, _, _, multimedia, _, reportes) = CrearUow();
        var reporte = new Reporte { Id = 5, MultimediaId = 3, Motivo = "Spam" };
        var contenido = new Multimedia { Id = 3, FileName = "reportada.mp3" };
        reportes.Setup(x => x.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(reporte);
        multimedia.Setup(x => x.GetByIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(contenido);
        var storage = new Mock<IFileStorage>();

        await new AdminService(uow.Object, storage.Object).ResolverReporteAsync(5, CancellationToken.None);

        Assert.True(reporte.Resuelto);
        multimedia.Verify(x => x.Remove(contenido), Times.Once);
        storage.Verify(x => x.Delete("reportada.mp3"), Times.Once);
    }
}
