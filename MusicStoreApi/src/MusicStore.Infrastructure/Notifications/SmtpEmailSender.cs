using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using MusicStore.Application.Common.Interfaces;

namespace MusicStore.Infrastructure.Notifications;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailOptions _options;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(EmailOptions options, ILogger<SmtpEmailSender> logger)
    {
        _options = options;
        _logger = logger;
    }

    public Task SendVerificationCodeAsync(string email, string codigo, CancellationToken cancellationToken)
        => EnviarAsync(
            email,
            "Código de verificación - Music Store HN",
            $"Tu código de verificación es {codigo}. Vence en 10 minutos.",
            cancellationToken);

    public Task SendTemporaryPasswordAsync(string email, string codigo, string claveTemporal, CancellationToken cancellationToken)
        => EnviarAsync(
            email,
            "Recuperación de contraseña - Music Store HN",
            $"Tu clave temporal es: {claveTemporal}\n" +
            $"También puedes usar el código {codigo} para elegir una nueva contraseña. Ambos vencen en 10 minutos.",
            cancellationToken);

    private async Task EnviarAsync(string email, string asunto, string cuerpo, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.Host) || string.IsNullOrWhiteSpace(_options.From))
            throw new InvalidOperationException("El correo SMTP no está configurado (Email:Host / Email:From)");

        using var cliente = new SmtpClient(_options.Host, _options.Port)
        {
            EnableSsl = _options.EnableSsl,
            Timeout = 10000,
            Credentials = string.IsNullOrWhiteSpace(_options.User)
                ? null
                : new NetworkCredential(_options.User, _options.Password)
        };

        using var mensaje = new MailMessage
        {
            From = new MailAddress(_options.From, _options.DisplayName),
            Subject = asunto,
            Body = cuerpo,
            IsBodyHtml = false
        };
        mensaje.To.Add(email);

        await cliente.SendMailAsync(mensaje, cancellationToken);
        _logger.LogInformation("Correo enviado a {Email} (asunto: {Asunto})", email, asunto);
    }
}
