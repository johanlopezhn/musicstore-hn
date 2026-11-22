using Microsoft.EntityFrameworkCore;
using Moq;
using MusicStore.Application.Common.Exceptions;
using MusicStore.Application.Common.Interfaces;
using MusicStore.Application.Common.Models;
using MusicStore.Application.Services;
using MusicStore.Domain.Entities;
using MusicStore.Infrastructure.Persistence.Repositories;
using MusicStore.Infrastructure.Security;

namespace MusicStore.Tests;

public class AuthServiceTests
{
    private const string Email = "user@test.hn";

    private static (AuthService Service, FakeEmailSender Correo, Mock<ITokenService> Tokens) CrearServicio(TestDb db)
    {
        var correo = new FakeEmailSender();
        var tokens = new Mock<ITokenService>();
        tokens.SetupGet(x => x.AccessTokenMinutes).Returns(30);
        tokens.Setup(x => x.CreateAccessToken(It.IsAny<Usuario>())).Returns("access-token");
        tokens.Setup(x => x.CreateRefreshToken()).Returns(() => Guid.NewGuid().ToString("N"));

        var service = new AuthService(new UnitOfWork(db.Db), new PasswordHasher(), tokens.Object, correo);
        return (service, correo, tokens);
    }

    private static Task<MessageResponse> Registrar(AuthService service)
        => service.RegisterAsync(
            new RegisterRequest { Nombre = "Prueba", Email = Email, Password = "Password123" },
            CancellationToken.None);

    [Fact]
    public async Task RegisterAsync_CodigoNoSeDevuelveYSeGuardaHasheado()
    {
        using var db = new TestDb();
        var (service, correo, _) = CrearServicio(db);

        var respuesta = await Registrar(service);

        Assert.Matches("^[0-9]{6}$", correo.UltimoCodigo!);
        Assert.DoesNotContain(correo.UltimoCodigo!, respuesta.Message);
        Assert.Equal(1, correo.TotalEnviados);
        var usuario = await db.Db.Usuarios.SingleAsync();
        Assert.NotEqual(correo.UltimoCodigo, usuario.CodigoVerificacion);
    }

    [Fact]
    public async Task RegisterAsync_PasswordSeGuardaConHashYSalt()
    {
        using var db = new TestDb();
        var (service, _, _) = CrearServicio(db);

        await Registrar(service);

        var usuario = await db.Db.Usuarios.SingleAsync();
        Assert.NotEqual("Password123", usuario.PasswordHash);
        Assert.False(string.IsNullOrWhiteSpace(usuario.PasswordSalt));
        Assert.True(new PasswordHasher().Verify("Password123", usuario.PasswordHash, usuario.PasswordSalt));
    }

    [Fact]
    public async Task RegisterAsync_CorreoDuplicado_LanzaConflict()
    {
        using var db = new TestDb();
        var (service, _, _) = CrearServicio(db);
        await Registrar(service);

        var ex = await Assert.ThrowsAsync<AppException>(() => Registrar(service));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task VerifyEmailAsync_CodigoIncorrecto_LanzaBadRequest()
    {
        using var db = new TestDb();
        var (service, correo, _) = CrearServicio(db);
        await Registrar(service);
        var incorrecto = correo.UltimoCodigo == "000000" ? "111111" : "000000";

        var ex = await Assert.ThrowsAsync<AppException>(() => service.VerifyEmailAsync(
            new VerifyEmailRequest { Email = Email, Codigo = incorrecto }, CancellationToken.None));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task VerifyEmailAsync_CodigoCorrecto_MarcaVerificadoYConsumeCodigo()
    {
        using var db = new TestDb();
        var (service, correo, _) = CrearServicio(db);
        await Registrar(service);

        await service.VerifyEmailAsync(
            new VerifyEmailRequest { Email = Email, Codigo = correo.UltimoCodigo }, CancellationToken.None);

        var usuario = await db.Db.Usuarios.SingleAsync();
        Assert.True(usuario.Verificado);
        Assert.Null(usuario.CodigoVerificacion);
    }

    [Fact]
    public async Task VerifyEmailAsync_CodigoExpirado_LanzaBadRequest()
    {
        using var db = new TestDb();
        var (service, correo, _) = CrearServicio(db);
        await Registrar(service);
        var usuario = await db.Db.Usuarios.SingleAsync();
        var partes = usuario.CodigoVerificacion!.Split('|');
        usuario.CodigoVerificacion = $"{partes[0]}|{partes[1]}|{DateTime.UtcNow.AddMinutes(-1).Ticks}|{partes[3]}";
        await db.Db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<AppException>(() => service.VerifyEmailAsync(
            new VerifyEmailRequest { Email = Email, Codigo = correo.UltimoCodigo }, CancellationToken.None));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task CodigoDeRecuperacion_NoSirveParaVerificarCorreo()
    {
        using var db = new TestDb();
        var (service, correo, _) = CrearServicio(db);
        await Registrar(service);
        await service.ForgotPasswordAsync(new EmailRequest { Email = Email }, CancellationToken.None);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.VerifyEmailAsync(
            new VerifyEmailRequest { Email = Email, Codigo = correo.UltimoCodigo }, CancellationToken.None));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task ResetPasswordAsync_CambiaHashYRevocaRefreshTokens()
    {
        using var db = new TestDb();
        var (service, correo, _) = CrearServicio(db);
        await Registrar(service);
        await service.VerifyEmailAsync(
            new VerifyEmailRequest { Email = Email, Codigo = correo.UltimoCodigo }, CancellationToken.None);
        var login = new LoginRequest { Email = Email, Password = "Password123" };
        await service.LoginAsync(login, CancellationToken.None);
        await service.LoginAsync(login, CancellationToken.None);
        var hashAntes = (await db.Db.Usuarios.SingleAsync()).PasswordHash;
        await service.ForgotPasswordAsync(new EmailRequest { Email = Email }, CancellationToken.None);

        await service.ResetPasswordAsync(
            new ResetPasswordRequest
            {
                Email = Email,
                Codigo = correo.UltimoCodigo,
                NuevaPassword = "Nueva12345"
            }, CancellationToken.None);

        var usuario = await db.Db.Usuarios.SingleAsync();
        Assert.NotEqual(hashAntes, usuario.PasswordHash);
        Assert.Null(usuario.CodigoVerificacion);
        var tokens = await db.Db.RefreshTokens.ToListAsync();
        Assert.Equal(2, tokens.Count);
        Assert.All(tokens, token => Assert.True(token.Revocado));
    }

    [Fact]
    public async Task RefreshAsync_TokenDeUnSoloUso_SegundoIntentoEs401()
    {
        using var db = new TestDb();
        var (service, correo, _) = CrearServicio(db);
        await Registrar(service);
        await service.VerifyEmailAsync(
            new VerifyEmailRequest { Email = Email, Codigo = correo.UltimoCodigo }, CancellationToken.None);
        var sesion = await service.LoginAsync(
            new LoginRequest { Email = Email, Password = "Password123" }, CancellationToken.None);

        var renovada = await service.RefreshAsync(
            new RefreshRequest { RefreshToken = sesion.RefreshToken }, CancellationToken.None);

        Assert.NotEqual(sesion.RefreshToken, renovada.RefreshToken);
        var ex = await Assert.ThrowsAsync<AppException>(() => service.RefreshAsync(
            new RefreshRequest { RefreshToken = sesion.RefreshToken }, CancellationToken.None));
        Assert.Equal(401, ex.StatusCode);
    }
}
