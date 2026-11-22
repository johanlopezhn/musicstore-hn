using Microsoft.Extensions.Logging;
using MusicStore.Application.Common.Interfaces;

namespace MusicStore.Infrastructure.Notifications;

/// <summary>Sin credenciales de Firebase la subida de contenido sigue funcionando, solo no hay push.</summary>
public sealed class NoOpPushNotifier : IPushNotifier
{
    private readonly ILogger<NoOpPushNotifier> _logger;

    public NoOpPushNotifier(ILogger<NoOpPushNotifier> logger)
    {
        _logger = logger;
    }

    public Task NotifyNewGroupContentAsync(
        int grupoId,
        int autorId,
        int multimediaId,
        string titulo,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Push omitido: Firebase:CredentialsJson no está configurado");
        return Task.CompletedTask;
    }
}
