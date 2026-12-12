using snowcoreBlog.Backend.Push.Options;

namespace snowcoreBlog.Backend.Push.Extensions.Startup;

public static class NtfyConfigurationExtensions
{
    public static IServiceCollection AddNtfyConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        // Defaults live on NtfyOptions; an absent "Ntfy" section (or empty
        // Ntfy__ServerUri from an unset Aspire parameter) keeps them.
        var ntfyOptions = configuration.GetSection("Ntfy").Get<NtfyOptions>() ?? new NtfyOptions();
        if (string.IsNullOrWhiteSpace(ntfyOptions.ServerUri))
            ntfyOptions = ntfyOptions with { ServerUri = NtfyOptions.DefaultServerUri };

        services.AddOptions<NtfyOptions>()
            .Bind(configuration.GetSection("Ntfy"));

        services.AddNtfyCator(options =>
        {
            options.Uri = ntfyOptions.ServerUri;
        });

        return services;
    }
}