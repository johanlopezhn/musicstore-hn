using Microsoft.Extensions.DependencyInjection;
using MusicStore.Application.Services;

namespace MusicStore.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuthService>();
        services.AddScoped<AdminService>();
        services.AddScoped<PerfilService>();
        services.AddScoped<GruposService>();
        services.AddScoped<MultimediaService>();
        services.AddScoped<FeedService>();
        return services;
    }
}
