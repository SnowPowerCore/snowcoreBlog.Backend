using MassTransit;
using snowcoreBlog.Backend.Infrastructure.Extensions;
using snowcoreBlog.Backend.Push.Core.Contracts;

namespace snowcoreBlog.Backend.Articles.Extensions.Startup;

public static class MassTransitConfigurationExtensions
{
    public static IServiceCollection AddMassTransitConfiguration(
        this IServiceCollection services,
        string rabbitMqConnectionString)
    {
        services.Configure<MassTransitHostOptions>(static options =>
        {
            options.WaitUntilStarted = true;
        });

        services.AddMassTransit(busConfigurator =>
        {
            // Request/response only: articles submissions send SendGenericPush to the
            // Push service (admin review notifications); this service consumes nothing.
            busConfigurator.AddRequestClient<SendGenericPush>();

            busConfigurator.UsingRabbitMq((context, config) =>
            {
                config.ConfigureJsonSerializerOptions(static options => options.SetJsonSerializationContext(ArticlesSerializationContext.Default));
                config.Host(rabbitMqConnectionString);
                config.ConfigureEndpoints(context);
            });
        });

        return services;
    }
}
