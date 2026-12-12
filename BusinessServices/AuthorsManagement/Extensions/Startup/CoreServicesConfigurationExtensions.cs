using snowcoreBlog.ApplicationLaunch.Implementations.BackgroundServices;
using snowcoreBlog.ApplicationLaunch.Interfaces;
using snowcoreBlog.Backend.AuthorsManagement.Services;
using snowcoreBlog.Backend.AuthorsManagement.Steps.AuthorAccounts.Create;
using snowcoreBlog.Backend.Gateway.Middleware.Middleware;
using StackExchange.Redis;

namespace snowcoreBlog.Backend.AuthorsManagement.Extensions.Startup;

public static class CoreServicesConfigurationExtensions
{
    public static IServiceCollection AddCoreServicesConfiguration(this IServiceCollection services)
    {
        services.AddSingleton<IApplicationLaunchService>(static sp =>
            new AuthorsManagementApplicationLaunchService(sp.GetRequiredService<IConnectionMultiplexer>()));
        services.AddScoped<UserCookieJsonWebTokenMiddleware>();
        services.AddScoped<CreateAuthorEntityForExistingUserStep>();

        // Profile editing (author display name; shared by the self-service and admin surfaces)
        services.AddScoped<Steps.AuthorAccounts.UpdateDisplayName.ResolveAuthorForDisplayNameUpdateStep>();
        services.AddScoped<Steps.AuthorAccounts.UpdateDisplayName.ValidateDisplayNameChangeAllowedStep>();
        services.AddScoped<Steps.AuthorAccounts.UpdateDisplayName.ValidateDisplayNameNotTakenStep>();
        services.AddScoped<Steps.AuthorAccounts.UpdateDisplayName.UpdateAuthorDisplayNameStep>();

        services.AddHostedService(static sp =>
            new ApplicationLaunchWorker(sp.GetRequiredService<IHostApplicationLifetime>(),
                sp.GetRequiredService<IApplicationLaunchService>()));

        return services;
    }
}