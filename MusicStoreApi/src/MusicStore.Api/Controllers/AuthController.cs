using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MusicStore.Application.Common.Models;
using MusicStore.Application.Services;

namespace MusicStore.Api.Controllers;

[AllowAnonymous]
[Route("api/auth")]
public class AuthController : ApiControllerBase
{
    private readonly AuthService _auth;

    public AuthController(AuthService auth)
    {
        _auth = auth;
    }

    [HttpPost("register")]
    public Task<MessageResponse> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
        => _auth.RegisterAsync(request, cancellationToken);

    [HttpPost("verify-email")]
    public Task<MessageResponse> VerifyEmail([FromBody] VerifyEmailRequest request, CancellationToken cancellationToken)
        => _auth.VerifyEmailAsync(request, cancellationToken);

    [HttpPost("resend-verification")]
    public Task<MessageResponse> ResendVerification([FromBody] EmailRequest request, CancellationToken cancellationToken)
        => _auth.ResendVerificationAsync(request, cancellationToken);

    [HttpPost("login")]
    public Task<AuthResponse> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
        => _auth.LoginAsync(request, cancellationToken);

    [HttpPost("refresh")]
    public Task<AuthResponse> Refresh([FromBody] RefreshRequest request, CancellationToken cancellationToken)
        => _auth.RefreshAsync(request, cancellationToken);

    [HttpPost("forgot-password")]
    public Task<MessageResponse> ForgotPassword([FromBody] EmailRequest request, CancellationToken cancellationToken)
        => _auth.ForgotPasswordAsync(request, cancellationToken);

    [HttpPost("reset-password")]
    public Task<MessageResponse> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
        => _auth.ResetPasswordAsync(request, cancellationToken);

    [HttpPost("logout")]
    public Task<MessageResponse> Logout([FromBody] RefreshRequest request, CancellationToken cancellationToken)
        => _auth.LogoutAsync(request, cancellationToken);
}
