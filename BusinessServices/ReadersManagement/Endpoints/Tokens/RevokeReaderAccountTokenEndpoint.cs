using System.Net;
using System.Net.Mime;
using System.Text.Json;
using FastEndpoints;
using MaybeResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using snowcoreBlog.Backend.Shared.Core.Constants;
using snowcoreBlog.Backend.Shared.Core.Tokens;
using snowcoreBlog.Backend.Infrastructure;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;
using StackExchange.Redis;

namespace snowcoreBlog.Backend.ReadersManagement.Endpoints.Tokens;

/// <summary>
/// Signs the current reader out: deletes the refresh-token record from Redis
/// (so the stored pair can no longer be rotated) and expires both auth cookies
/// on the response. Intentionally AllowAnonymous вЂ” sign-out must never fail
/// with 401, and the caller is identified by the refresh-token cookie alone.
/// The antiforgery check is enabled because this is a state-changing action.
/// </summary>
public class RevokeReaderAccountTokenEndpoint(IHttpContextAccessor httpContextAccessor,
                                             TokenRevocationRegistry tokenRevocationRegistry,
                                             IConnectionMultiplexer redis) : EndpointWithoutRequest<ApiResponse?>
{
    public required IOptions<JsonOptions> JsonOptions { get; set; }
    public override void Configure()
    {
        Post("tokens/revoke");
        Version(1);
        SerializerContext(ReadersManagementSerializationContext.Default);
        AllowAnonymous();
        EnableAntiforgery();
        Description(b => b
            .WithTags(ApiTagConstants.Tokens)
            .Produces<ApiResponse>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var context = httpContextAccessor.HttpContext;
        if (context?.Request.Cookies.TryGetValue(AuthCookieConstants.UserRefreshTokenCookieName, out var refreshToken) == true &&
            !string.IsNullOrWhiteSpace(refreshToken))
        {
            var db = redis.GetDatabase();
            var recordKey = ReaderRefreshTokenConstants.RefreshTokenKey(refreshToken);

            // Atomic read-and-delete: a concurrent refresh must not resurrect the record.
            var recordJson = await db.StringGetDeleteAsync(recordKey);
            if (recordJson.HasValue)
            {
                var record = JsonSerializer.Deserialize(recordJson.ToString(), InfrastructureSerializationContext.Default.ReaderRefreshTokenRecord);
                if (record is not default(ReaderRefreshTokenRecord))
                {
                    // Only clear the "current token" pointer when it still points at
                    // the revoked token вЂ” another login may have rotated it already.
                    var userCurrentKey = ReaderRefreshTokenConstants.UserCurrentRefreshTokenKey(record.UserId);
                    var current = await db.StringGetAsync(userCurrentKey);
                    if (current.HasValue && string.Equals(current.ToString(), refreshToken, StringComparison.Ordinal))
                        await db.KeyDeleteAsync(userCurrentKey);
                }
            }
        }
        // Revoke the live access token as well: parse the jti out of the
        // access cookie WITHOUT validating it (the gateway enforces signature
        // and lifetime; here we only need the identifier to place the
        // revocation marker). Malformed/absent cookies simply skip this step.
        if (context?.Request.Cookies.TryGetValue(AuthCookieConstants.UserAccessTokenCookieName, out var accessToken) == true &&
            !string.IsNullOrWhiteSpace(accessToken))
        {
            try
            {
                var parsed = new JsonWebTokenHandler().ReadToken(accessToken) as JsonWebToken;
                if (parsed is not default(JsonWebToken) &&
                    parsed.TryGetPayloadValue(JwtRegisteredClaimNames.Jti, out string? tokenId) &&
                    !string.IsNullOrWhiteSpace(tokenId))
                {
                    await tokenRevocationRegistry.RevokeAsync(tokenId, ct);
                }
            }
            catch (ArgumentException)
            {
                // Not a parseable JWT (legacy cookie format) — nothing to revoke.
            }
            catch (JsonException)
            {
                // Same as above: the cookie never came from the token mint.
            }
        }
        // Always expire both cookies, even when no refresh cookie was present вЂ”
        // the browser pair must never survive a sign-out attempt. Also expire
        // the BitzArt.Blazor.Auth-named cookies: when sign-in completed through
        // the Blazor host, those are the only auth cookies the browser holds.
        var responseCookies = context?.Response.Cookies;
        responseCookies?.Delete(AuthCookieConstants.UserAccessTokenCookieName);
        responseCookies?.Delete(AuthCookieConstants.UserRefreshTokenCookieName);
        responseCookies?.Delete(AuthCookieConstants.BitzArtAccessTokenCookieName);
        responseCookies?.Delete(AuthCookieConstants.BitzArtRefreshTokenCookieName);

        var result = Maybe.Create(new RevokeReaderAccountTokenResultDto());

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }
}
