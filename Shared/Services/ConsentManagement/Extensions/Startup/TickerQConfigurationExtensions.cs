using TickerQ.Dashboard.DependencyInjection;
using TickerQ.DependencyInjection;
using TickerQ.Utilities;
using TickerQ.Utilities.Entities;
using TickerQ.Utilities.Interfaces;
using snowcoreBlog.Backend.ConsentManagement.Services;

namespace snowcoreBlog.Backend.ConsentManagement.Extensions.Startup;

public static class TickerQConfigurationExtensions
{
    /// <summary>
    /// Registers TickerQ as the scheduler for the consent retention pass.
    /// Uses TickerQ's in-memory persistence deliberately: the TickerQ 10.x Redis provider
    /// namespaces all keys under a fixed "tq:" prefix with no per-application partition, so
    /// pointing this service at the shared <c>cache</c> instance would make hosts claim
    /// each other's cron occurrences. Cron tickers are re-seeded on every startup regardless,
    /// so in-memory persistence loses nothing. The dashboard is enabled by default
    /// (basic-auth when credentials are configured under <c>TickerQ:Dashboard</c>).
    /// </summary>
    public static IServiceCollection AddTickerQConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        services.MapTicker<RetireStaleConsentJob>();
        services.AddTickerQ(options =>
        {
            ConfigureDashboard(options, configuration, requireAuthentication: false);
        });

        return services;
    }

    /// <summary>
    /// Seeds/migrates the retention cron and activates the TickerQ scheduler.
    /// Call once after <c>Build()</c>, after <c>MapEndpoints()</c>.
    /// </summary>
    public static async Task UseTickerQConfigurationAsync(this WebApplication app)
    {
        var provider = app.Services.GetRequiredService<ITickerPersistenceProvider<TimeTickerEntity, CronTickerEntity>>();
        var functionName = TickerFunctionProvider.GetFunctionName<RetireStaleConsentJob>();
        await provider.MigrateDefinedCronTickers([(functionName, RetireStaleConsentJob.DailyCronExpression)]);

        app.UseTickerQ();
    }

    private static void ConfigureDashboard(
        TickerOptionsBuilder<TimeTickerEntity, CronTickerEntity> options,
        IConfiguration configuration,
        bool requireAuthentication)
    {
        var enabled = configuration.GetValue("TickerQ:Dashboard:Enabled", !requireAuthentication);
        if (!enabled)
        {
            return;
        }

        var username = configuration["TickerQ:Dashboard:Username"];
        var password = configuration["TickerQ:Dashboard:Password"];
        var hasCredentials = !string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password);

        // Refuse to expose an unauthenticated dashboard on hosts that require auth
        // (the gateway sits on the public ingress).
        if (requireAuthentication && !hasCredentials)
        {
            return;
        }

        options.AddDashboard(dashboard =>
        {
            if (hasCredentials)
            {
                dashboard.WithBasicAuth(username!, password!);
            }
        });
    }
}