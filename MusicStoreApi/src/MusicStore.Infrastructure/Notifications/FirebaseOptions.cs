using Microsoft.Extensions.Configuration;

namespace MusicStore.Infrastructure.Notifications;

public sealed class FirebaseOptions
{
    public string CredentialsJson { get; set; } = string.Empty;

    public static FirebaseOptions FromConfiguration(IConfiguration configuration) => new()
    {
        CredentialsJson = configuration["Firebase:CredentialsJson"] ?? string.Empty
    };
}
