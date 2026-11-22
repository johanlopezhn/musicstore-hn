using Microsoft.Extensions.Logging;
using MusicStore.Application.Common.Interfaces;

namespace MusicStore.Infrastructure.Notifications;

/// <summary>Solo para desarrollo: muestra el código en consola cuando no hay SMTP configurado.</summary>
public class LoggingEmailSender : IEmailSender
{
    private readonly ILogger<LoggingEmailSender> _logger;

    public LoggingEmailSender(ILogger<LoggingEmailSender> logger)
    {
        _logger = logger;
    }

    public Task SendVerificationCodeAsync(string email, string codigo, CancellationToken cancellationToken)
    {
        _logger.LogWarning("[DESARROLLO] Codigo de verificacion para {Email}: {Codigo}", email, codigo);
        return Task.CompletedTask;
    }

    public Task SendTemporaryPasswordAsync(string email, string codigo, string claveTemporal, CancellationToken cancellationToken)
    {
        _logger.LogWarning("[DESARROLLO] Clave temporal para {Email}: {ClaveTemporal} (codigo {Codigo})", email, claveTemporal, codigo);
        return Task.CompletedTask;
    }
}
