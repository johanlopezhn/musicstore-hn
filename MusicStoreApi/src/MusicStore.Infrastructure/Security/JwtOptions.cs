using Microsoft.Extensions.Configuration;

namespace MusicStore.Infrastructure.Security;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "MusicStoreHN";
    public string Audience { get; set; } = "MusicStoreApp";
    public int AccessMinutes { get; set; } = 30;

    public static JwtOptions FromConfiguration(IConfiguration configuration)
    {
        var key = configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < 32)
            throw new InvalidOperationException(
                "Configura Jwt:Key con al menos 32 caracteres. En producción usa la variable de entorno Jwt__Key.");

        var minutes = 30;
        if (int.TryParse(configuration["Jwt:AccessMinutes"], out var parsed) && parsed > 0)
            minutes = parsed;

        return new JwtOptions
        {
            Key = key,
            Issuer = configuration["Jwt:Issuer"] ?? "MusicStoreHN",
            Audience = configuration["Jwt:Audience"] ?? "MusicStoreApp",
            AccessMinutes = minutes
        };
    }
}
