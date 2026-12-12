using System.Text.Json.Serialization;
using MassTransit;
using snowcoreBlog.Backend.UrlShortener.Features;
using snowcoreBlog.Backend.Infrastructure.Extensions;

namespace snowcoreBlog.Backend.UrlShortener.Extensions.Startup;

public static class MassTransitConfigurationExtensions
{
    public static IServiceCollection AddMassTransitConfiguration(
        this IServiceCollection services,
        string? rabbitMqConnectionString)
    {
        services.Configure<MassTransitHostOptions>(static options =>
        {
            options.WaitUntilStarted = true;
        });

        services.AddMassTransit(busConfigurator =>
        {
            busConfigurator.AddConsumer<EnsureShortUrlConsumer>();
            busConfigurator.ConfigureHttpJsonOptions(static o =>
            {
                o.SerializerOptions.NumberHandling = JsonNumberHandling.AllowReadingFromString;
                o.SerializerOptions.SetJsonSerializationContext(UrlShortenerSerializationContext.Default);
            });
            busConfigurator.UsingRabbitMq((context, config) =>
            {
                config.ConfigureJsonSerializerOptions(static options => options.SetJsonSerializationContext(UrlShortenerSerializationContext.Default));
                config.Host(rabbitMqConnectionString);
                config.ConfigureEndpoints(context);
            });
        });

        return services;
    }
}
