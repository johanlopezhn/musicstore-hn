namespace MusicStore.Application.Common.Interfaces;

public interface IEmailSender
{
    Task SendVerificationCodeAsync(string email, string codigo, CancellationToken cancellationToken);
    Task SendTemporaryPasswordAsync(string email, string codigo, string claveTemporal, CancellationToken cancellationToken);
}
