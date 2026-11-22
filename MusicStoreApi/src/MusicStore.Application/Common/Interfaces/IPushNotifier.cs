namespace MusicStore.Application.Common.Interfaces;

public interface IPushNotifier
{
    Task NotifyNewGroupContentAsync(
        int grupoId,
        int autorId,
        int multimediaId,
        string titulo,
        CancellationToken cancellationToken);
}
