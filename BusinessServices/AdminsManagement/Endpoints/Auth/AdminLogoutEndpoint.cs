using System.Net;
using System.Net.Mime;
using FastEndpoints;
using MaybeResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.Backend.AdminsManagement.Services;
using snowcoreBlog.Backend.Shared.Core.Constants;
using snowcoreBlog.Backend.Shared.Core.Tokens;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;

namespace snowcoreBlog.Backend.AdminsManagement.Endpoints.Auth;

/// <summary>
/// Signs the admin out: clears the auth cookie AND revokes the live access
/// token via its jti (parsed from the cookie WITHOUT validating it — the
/// gateway enforces signature/lifetime; only the identifier is needed here).
/// </summary>
public class AdminLogoutEndpoint(AdminTokenPairIssuer tokenIssuer,
                                 TokenRevocationRegistry tokenRevocationRegistry,
                                 IHttpContextAccessor httpContextAccessor) : EndpointWithoutRequest<ApiResponse?>
{
    public required IOptions<JsonOptions> JsonOptions { get; set; }

    public override void Configure()
    {
        Post("logout");
        Version(1);
        SerializerContext(AdminsManagementSerializationContext.Default);
        AllowAnonymous();
        Description(b => b
            .WithTags(ApiTagConstants.Administration)
            .Produces<ApiResponse>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var request = httpContextAccessor.HttpContext?.Request;
        if (request?.Cookies.TryGetValue(AuthCookieConstants.AdminAccessTokenCookieName, out var adminToken) == true &&
            !string.IsNullOrWhiteSpace(adminToken))
        {
            try
            {
                var parsed = new JsonWebTokenHandler().ReadToken(adminToken) as JsonWebToken;
                if (parsed is not default(JsonWebToken) &&
                    parsed.TryGetPayloadValue(JwtRegisteredClaimNames.Jti, out string? tokenId) &&
                    !string.IsNullOrWhiteSpace(tokenId))
                {
                    await tokenRevocationRegistry.RevokeAsync(tokenId, ct);
                }
            }
            catch (ArgumentException)
            {
                // Not a parseable JWT (legacy cookie) — cookie clear is enough.
            }
            catch (System.Text.Json.JsonException)
            {
                // Same as above: cookie content never came from the token mint.
            }
        }

        tokenIssuer.ClearCookie();

        var result = Maybe.Create(new AdminLogoutResultDto());

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }
}
