using snowcoreBlog.Backend.ConsentManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.Backend.ConsentManagement.Repositories.Marten;
using snowcoreBlog.Backend.ConsentManagement.Steps.Consent.Save;

namespace snowcoreBlog.Backend.ConsentManagement.Extensions.Startup;

public static class CoreServicesConfigurationExtensions
{
    public static IServiceCollection AddCoreServicesConfiguration(this IServiceCollection services)
    {
        // Repositories
        services.AddScoped<ICookieConsentRepository, CookieConsentRepository>();

        // Steps
        services.AddScoped<ValidatePolicyVersionStep>();
        services.AddScoped<ResolveExistingConsentStep>();
        services.AddScoped<PersistCookieConsentStep>();

        return services;
    }
}