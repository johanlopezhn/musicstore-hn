using MusicStore.Application.Common.Interfaces;

namespace MusicStore.Tests;

public sealed class FakeEmailSender : IEmailSender
{
    public string? UltimoEmail { get; private set; }
    public string? UltimoCodigo { get; private set; }
    public string? UltimaClaveTemporal { get; private set; }
    public int TotalEnviados { get; private set; }

    public Task SendVerificationCodeAsync(string email, string codigo, CancellationToken cancellationToken)
    {
        UltimoEmail = email;
        UltimoCodigo = codigo;
        TotalEnviados++;
        return Task.CompletedTask;
    }

    public Task SendTemporaryPasswordAsync(string email, string codigo, string claveTemporal, CancellationToken cancellationToken)
    {
        UltimoEmail = email;
        UltimoCodigo = codigo;
        UltimaClaveTemporal = claveTemporal;
        TotalEnviados++;
        return Task.CompletedTask;
    }
}
