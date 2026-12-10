using Marten;
using Marten.Services;
using snowcoreBlog.Backend.ConsentManagement.Core.Entities.Consent;
using snowcoreBlog.Backend.ConsentManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.Backend.ConsentManagement.Repositories.Marten;
using snowcoreBlog.Backend.ConsentManagement.Serialization;

namespace snowcoreBlog.Backend.ConsentManagement.Extensions.Startup;

public static class MartenConfigurationExtensions
{
    private static readonly SystemTextJsonSerializer _serializer = new();

    public static IServiceCollection AddMartenConfiguration(this IServiceCollection services)
    {
        services.AddMarten(options =>
        {
            options.RegisterDocumentType<CookieConsentEntity>();
            options.Schema.For<CookieConsentEntity>()
                .Index(static x => x.ConsentId, static x =>
                {
                    x.Name = "uidx_cookie_consent_consent_id";
                    x.IsUnique = true;
                });

            _serializer.UseTypeInfoResolver(ConsentManagementSerializationContext.Default);
            options.Serializer(_serializer);
            options.Policies.AllDocumentsSoftDeleted();
        })
            .UseLightweightSessions()
            .UseNpgsqlDataSource();

        services.AddScoped<ICookieConsentRepository, CookieConsentRepository>();

        return services;
    }
}