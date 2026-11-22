using System.Globalization;
using System.Security.Cryptography;
using MusicStore.Application.Common.Exceptions;
using MusicStore.Application.Common.Interfaces;
using MusicStore.Application.Common.Interfaces.Repositories;
using MusicStore.Application.Common.Models;
using MusicStore.Domain.Entities;

namespace MusicStore.Application.Services;

public class AuthService
{
    private const int CodeExpirationMinutes = 10;
    private const string VerificationPurpose = "verify";
    private const string ResetPurpose = "reset";

    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly IEmailSender _email;

    public AuthService(IUnitOfWork uow, IPasswordHasher hasher, ITokenService tokens, IEmailSender email)
    {
        _uow = uow;
        _hasher = hasher;
        _tokens = tokens;
        _email = email;
    }

    public async Task<MessageResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var nombre = (request.Nombre ?? string.Empty).Trim();
        var email = NormalizeEmail(request.Email);
        var password = request.Password ?? string.Empty;

        if (nombre.Length < 2) throw AppException.BadRequest("El nombre debe tener al menos 2 caracteres");
        if (email.Length < 5 || !email.Contains('@') || email.EndsWith('@'))
            throw AppException.BadRequest("El correo electrónico no es válido");
        if (password.Length < 8)
            throw AppException.BadRequest("La contraseña debe tener al menos 8 caracteres");

        if (await _uow.Usuarios.ExistsByEmailAsync(email, cancellationToken))
            throw AppException.Conflict("Ese correo ya está registrado");

        var (hash, salt) = _hasher.Hash(password);
        var (codigoAlmacenado, codigo) = IssueCode(VerificationPurpose);
        _uow.Usuarios.Add(new Usuario
        {
            Nombre = nombre,
            Email = email,
            PasswordHash = hash,
            PasswordSalt = salt,
            Rol = "Usuario",
            Verificado = false,
            CodigoVerificacion = codigoAlmacenado
        });
        await _uow.SaveChangesAsync(cancellationToken);
        await _email.SendVerificationCodeAsync(email, codigo, cancellationToken);

        return new MessageResponse
        {
            Message = "Usuario registrado. Enviamos un código de verificación a tu correo electrónico."
        };
    }

    public async Task<MessageResponse> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var usuario = await _uow.Usuarios.GetByEmailAsync(email, cancellationToken)
            ?? throw AppException.NotFound("No existe una cuenta con ese correo");

        if (usuario.Verificado)
            return new MessageResponse { Message = "El correo ya estaba verificado. Ya puedes iniciar sesión." };

        if (!CodeIsValid(request.Codigo, usuario.CodigoVerificacion, VerificationPurpose))
            throw AppException.BadRequest("El código de verificación no es válido o expiró");

        usuario.Verificado = true;
        usuario.CodigoVerificacion = null;
        await _uow.SaveChangesAsync(cancellationToken);
        return new MessageResponse { Message = "Correo verificado. Ya puedes iniciar sesión." };
    }

    public async Task<MessageResponse> ResendVerificationAsync(EmailRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var usuario = await _uow.Usuarios.GetByEmailAsync(email, cancellationToken);
        const string mensaje = "Si el correo existe y aún no está verificado, enviamos un nuevo código.";

        if (usuario is null || usuario.Verificado)
            return new MessageResponse { Message = mensaje };

        var (codigoAlmacenado, codigo) = IssueCode(VerificationPurpose);
        usuario.CodigoVerificacion = codigoAlmacenado;
        await _uow.SaveChangesAsync(cancellationToken);
        await _email.SendVerificationCodeAsync(email, codigo, cancellationToken);
        return new MessageResponse { Message = mensaje };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var password = request.Password ?? string.Empty;

        var usuario = await _uow.Usuarios.GetByEmailAsync(email, cancellationToken);
        if (usuario is null || !_hasher.Verify(password, usuario.PasswordHash, usuario.PasswordSalt))
            throw AppException.Unauthorized("Correo o contraseña incorrectos");
        if (!usuario.Verificado)
            throw new AppException(403, "Debes verificar tu correo antes de iniciar sesión");
        if (!string.IsNullOrWhiteSpace(request.FcmToken))
            usuario.FcmToken = request.FcmToken.Trim();

        return await CreateSessionAsync(usuario, cancellationToken);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken)
    {
        var value = request.RefreshToken ?? string.Empty;
        if (string.IsNullOrWhiteSpace(value))
            throw AppException.Unauthorized("Sesión expirada. Inicia sesión de nuevo");

        var token = await _uow.RefreshTokens.GetByValueAsync(value, cancellationToken);

        if (token is null || token.Revocado || token.Expira <= DateTime.UtcNow)
            throw AppException.Unauthorized("Sesión expirada. Inicia sesión de nuevo");
        if (!token.Usuario.Verificado)
            throw new AppException(403, "Debes verificar tu correo antes de iniciar sesión");

        token.Revocado = true;
        return await CreateSessionAsync(token.Usuario, cancellationToken);
    }

    public async Task<MessageResponse> LogoutAsync(RefreshRequest request, CancellationToken cancellationToken)
    {
        var value = request.RefreshToken ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(value))
        {
            var token = await _uow.RefreshTokens.GetByValueAsync(value, cancellationToken);
            if (token is not null)
            {
                token.Revocado = true;
                await _uow.SaveChangesAsync(cancellationToken);
            }
        }
        return new MessageResponse { Message = "Sesión cerrada correctamente" };
    }

    public async Task<MessageResponse> ForgotPasswordAsync(EmailRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var usuario = await _uow.Usuarios.GetByEmailAsync(email, cancellationToken);
        if (usuario is not null)
        {
            var (codigoAlmacenado, codigo) = IssueCode(ResetPurpose);
            var claveTemporal = GenerarClaveTemporal();
            var (hash, salt) = _hasher.Hash(claveTemporal);

            usuario.CodigoVerificacion = codigoAlmacenado;
            usuario.PasswordHash = hash;
            usuario.PasswordSalt = salt;

            var activos = await _uow.RefreshTokens.GetActiveByUserAsync(usuario.Id, cancellationToken);
            foreach (var token in activos) token.Revocado = true;

            await _uow.SaveChangesAsync(cancellationToken);
            await _email.SendTemporaryPasswordAsync(email, codigo, claveTemporal, cancellationToken);
        }
        return new MessageResponse
        {
            Message = "Si el correo existe, enviamos una clave temporal y un código de recuperación a tu correo electrónico."
        };
    }

    public async Task<MessageResponse> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var nueva = request.NuevaPassword ?? string.Empty;
        if (nueva.Length < 8)
            throw AppException.BadRequest("La nueva contraseña debe tener al menos 8 caracteres");

        var usuario = await _uow.Usuarios.GetByEmailAsync(email, cancellationToken)
            ?? throw AppException.NotFound("No existe una cuenta con ese correo");

        if (!CodeIsValid(request.Codigo, usuario.CodigoVerificacion, ResetPurpose))
            throw AppException.BadRequest("El código de recuperación no es válido o expiró");

        var (hash, salt) = _hasher.Hash(nueva);
        usuario.PasswordHash = hash;
        usuario.PasswordSalt = salt;
        usuario.CodigoVerificacion = null;

        var activos = await _uow.RefreshTokens.GetActiveByUserAsync(usuario.Id, cancellationToken);
        foreach (var token in activos) token.Revocado = true;

        await _uow.SaveChangesAsync(cancellationToken);
        return new MessageResponse { Message = "Contraseña actualizada. Ya puedes iniciar sesión." };
    }

    private async Task<AuthResponse> CreateSessionAsync(Usuario usuario, CancellationToken cancellationToken)
    {
        var access = _tokens.CreateAccessToken(usuario);
        var refresh = _tokens.CreateRefreshToken();

        _uow.RefreshTokens.Add(new RefreshToken
        {
            Token = refresh,
            UsuarioId = usuario.Id,
            Expira = DateTime.UtcNow.AddDays(7)
        });
        await _uow.SaveChangesAsync(cancellationToken);

        return new AuthResponse
        {
            AccessToken = access,
            RefreshToken = refresh,
            ExpiraEnMinutos = _tokens.AccessTokenMinutes,
            Usuario = usuario.ToDto()
        };
    }

    private static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    private static string GenerarClaveTemporal()
    {
        const string alfabeto = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";
        var bytes = RandomNumberGenerator.GetBytes(12);
        return new string(bytes.Select(b => alfabeto[b % alfabeto.Length]).ToArray());
    }

    private (string Almacenado, string Codigo) IssueCode(string proposito)
    {
        var codigo = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        var (hash, salt) = _hasher.Hash(codigo);
        var expira = DateTime.UtcNow.AddMinutes(CodeExpirationMinutes).Ticks;
        return ($"{hash}|{salt}|{expira}|{proposito}", codigo);
    }

    private bool CodeIsValid(string? code, string? stored, string proposito)
    {
        var value = (code ?? string.Empty).Trim();
        if (value.Length != 6 || !value.All(char.IsDigit) || string.IsNullOrWhiteSpace(stored))
            return false;

        var parts = stored.Split('|');
        if (parts.Length != 4 || parts[3] != proposito) return false;
        if (!long.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var expira))
            return false;
        if (DateTime.UtcNow.Ticks > expira) return false;

        return _hasher.Verify(value, parts[0], parts[1]);
    }
}
