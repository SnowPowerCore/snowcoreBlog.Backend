using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using snowcoreBlog.Backend.AspireYarpGateway.Constants;
using snowcoreBlog.Backend.Shared.Core.Constants;
using snowcoreBlog.Backend.Shared.Core.Tokens;
using StackExchange.Redis;

namespace snowcoreBlog.Backend.AspireYarpGateway.Extensions;

public static class WebApplicationBuilderExtensions
{
    public static AuthenticationBuilder AddMultipleAuthentications(this IServiceCollection services, params string[] keys)
    {
        // Revocation registry rides on the shared Redis client; only wire it
        // when the gateway actually got one (fail-open without it).
        if (services.Any(static d => d.ServiceType == typeof(IConnectionMultiplexer)))
        {
            services.AddSingleton<TokenRevocationRegistry>();
        }

        return services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = SecurityConstants.UserSchemeName;
                options.DefaultSignInScheme = SecurityConstants.UserSchemeName;
                options.DefaultChallengeScheme = SecurityConstants.UserSchemeName;
            })
            .AddJwtBearer(SecurityConstants.UserSchemeName, options =>
            {
                options.RequireHttpsMetadata = true;
                options.SaveToken = true;
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = RejectRevokedTokenAsync
                };
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = SecurityConstants.UserIssuer,
                    ValidateIssuer = true,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(keys.First())
                    )
                };
            })
            .AddJwtBearer(SecurityConstants.AdminSchemeName, options =>
            {
                options.RequireHttpsMetadata = true;
                options.SaveToken = true;
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var adminToken = context.Request.Cookies[AuthCookieConstants.AdminAccessTokenCookieName];
                        if (!string.IsNullOrWhiteSpace(adminToken))
                        {
                            context.Token = adminToken;
                        }

                        return Task.CompletedTask;
                    },
                    OnTokenValidated = RejectRevokedTokenAsync
                };
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = SecurityConstants.AdminIssuer,
                    ValidateIssuer = true,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(keys.Last())
                    )
                };
            });
    }

    /// <summary>
    /// Shared enforcement of the revocation registry: a validated JWT whose
    /// <c>jti</c> carries an active revocation marker is rejected. Tokens
    /// without a <c>jti</c> (minted before the registry existed) pass through.
    /// When Redis is unreachable the check fails OPEN — signature and lifetime
    /// validation still apply, availability is never sacrificed for the
    /// best-effort revocation overlay.
    /// </summary>
    private static async Task RejectRevokedTokenAsync(TokenValidatedContext context)
    {
        if (context.SecurityToken is not JsonWebToken jwt ||
            !jwt.TryGetPayloadValue(JwtRegisteredClaimNames.Jti, out string? tokenId) ||
            string.IsNullOrWhiteSpace(tokenId))
        {
            return;
        }

        var registry = context.HttpContext.RequestServices.GetService<TokenRevocationRegistry>();
        if (registry is default(TokenRevocationRegistry))
        {
            return;
        }

        try
        {
            if (await registry.IsRevokedAsync(tokenId, context.HttpContext.RequestAborted))
            {
                context.Fail("Access token has been revoked.");
            }
        }
        catch
        {
            // Fail open: revocation must not take the whole gateway down.
        }
    }
}