using System.Net.Mime;
using FastEndpoints;

namespace snowcoreBlog.Backend.ConsentManagement.Extensions.Startup;

public static class MiddlewareConfigurationExtensions
{
    public static WebApplication UseMiddlewareConfiguration(this WebApplication app)
    {
        app.UseHttpsRedirection()
            .UseAuthentication()
            .UseAuthorization();

        return app;
    }

    public static WebApplication UseCustomMiddlewareConfiguration(this WebApplication app)
    {
        app.UseAntiforgeryFE(additionalContentTypes: [MediaTypeNames.Application.Json]);

        return app;
    }
}