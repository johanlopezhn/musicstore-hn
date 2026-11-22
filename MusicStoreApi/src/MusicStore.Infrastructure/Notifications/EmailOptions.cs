using Microsoft.Extensions.Configuration;

namespace MusicStore.Infrastructure.Notifications;

public sealed class EmailOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public string DisplayName { get; set; } = "Music Store HN";

    public static EmailOptions FromConfiguration(IConfiguration configuration) => new()
    {
        Host = configuration["Email:Host"] ?? string.Empty,
        Port = int.TryParse(configuration["Email:Port"], out var port) ? port : 587,
        EnableSsl = !string.Equals(configuration["Email:EnableSsl"], "false", StringComparison.OrdinalIgnoreCase),
        User = configuration["Email:User"] ?? string.Empty,
        Password = configuration["Email:Password"] ?? string.Empty,
        From = configuration["Email:From"] ?? configuration["Email:User"] ?? string.Empty,
        DisplayName = configuration["Email:DisplayName"] ?? "Music Store HN"
    };
}
