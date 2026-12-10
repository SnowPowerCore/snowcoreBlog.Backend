using Scalar.AspNetCore;

namespace snowcoreBlog.Backend.ConsentManagement.Extensions.Startup;

public static class OpenApiConfigurationExtensions
{
    public static WebApplication UseOpenApiConfiguration(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
            app.MapOpenApi("/openapi/{documentName}.json");
            app.MapScalarApiReference(o =>
            {
                o.DarkMode = true;
            });
        }

        return app;
    }
}