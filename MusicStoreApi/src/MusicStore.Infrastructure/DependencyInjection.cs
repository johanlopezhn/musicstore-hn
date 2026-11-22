using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MusicStore.Application.Common.Interfaces;
using MusicStore.Application.Common.Interfaces.Repositories;
using MusicStore.Infrastructure.Notifications;
using MusicStore.Infrastructure.Persistence;
using MusicStore.Infrastructure.Persistence.Repositories;
using MusicStore.Infrastructure.Security;
using MusicStore.Infrastructure.Storage;

namespace MusicStore.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool esDesarrollo = true)
    {
        var connectionString = configuration["ConnectionStrings:Default"] ?? "Data Source=musicstore.db";
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddSingleton(new StorageOptions
        {
            Root = configuration["Storage:Root"] ?? "Storage"
        });

        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IFileStorage, LocalFileStorage>();

        var firebaseCredentials = configuration["Firebase:CredentialsJson"];
        if (!string.IsNullOrWhiteSpace(firebaseCredentials))
        {
            services.AddSingleton(FirebaseOptions.FromConfiguration(configuration));
            services.AddScoped<IPushNotifier, FirebasePushNotifier>();
        }
        else
        {
            services.AddScoped<IPushNotifier, NoOpPushNotifier>();
        }

        var emailHost = configuration["Email:Host"];
        if (!string.IsNullOrWhiteSpace(emailHost))
        {
            services.AddSingleton(EmailOptions.FromConfiguration(configuration));
            services.AddScoped<IEmailSender, SmtpEmailSender>();
        }
        else if (esDesarrollo)
        {
            services.AddScoped<IEmailSender, LoggingEmailSender>();
        }
        else
        {
            throw new InvalidOperationException(
                "Configura Email:Host, Email:User, Email:Password y Email:From para enviar correos en producción.");
        }

        return services;
    }
}
