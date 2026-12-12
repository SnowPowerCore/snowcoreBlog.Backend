using System.Text.Json;
using MassTransit;
using MaybeResults;
using Microsoft.Extensions.Options;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.AspireYarpGateway.Core.Contracts;
using snowcoreBlog.Backend.Shared.Core.Constants;
using snowcoreBlog.Backend.Infrastructure;
using snowcoreBlog.Backend.ReadersManagement.Context;
using snowcoreBlog.Backend.ReadersManagement.Delegates;
using snowcoreBlog.Backend.ReadersManagement.Extensions;
using snowcoreBlog.Backend.ReadersManagement.Options;
using snowcoreBlog.Backend.ReadersManagement.Services;
using snowcoreBlog.Backend.Shared.Core.Tokens;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Utilities.DataResult;
using StackExchange.Redis;

namespace snowcoreBlog.Backend.ReadersManagement.Steps.Tokens;

public sealed class RotateReaderTokenPairStep(
    IHttpContextAccessor httpContextAccessor,
    IRequestClient<GetUserTokenPairWithPayload> requestClient,
    IOptions<ReaderAccountTokenRequirementOptions> tokenReqOpts,
    ReaderAccountTokenPairIssuer tokenPairIssuer,
    TokenRevocationRegistry tokenRevocationRegistry,
    IConnectionMultiplexer redis) : IStep<RefreshReaderJwtPairDelegate, RefreshReaderJwtPairContext, IMaybe<RefreshReaderAccountTokenResultDto>>
{
    public async Task<IMaybe<RefreshReaderAccountTokenResultDto>> InvokeAsync(
        RefreshReaderJwtPairContext context,
        RefreshReaderJwtPairDelegate next,
        CancellationToken token = default)
    {
        var refreshToken = context.RefreshToken;
        var record = context.Record;
        if (string.IsNullOrWhiteSpace(refreshToken) || record is default(ReaderRefreshTokenRecord))
        {
            return RefreshTokenInvalidError<RefreshReaderAccountTokenResultDto>.Create(
                "Invalid refresh token.");
        }

        var tokenRequest = tokenReqOpts.Value.ToGetUserTokenPairWithPayload();
        foreach (var kv in record.Claims)
            tokenRequest.Claims[kv.Key] = kv.Value;

        // Re-ask the configured claim providers so claims granted after sign-in
        // (e.g. a reader that became an author) are picked up without forcing a
        // full re-authentication. Base claims from the stored record stay in
        // place; fresh provider claims override them. Provider outages are
        // tolerated by the issuer вЂ” the record claims are then kept as-is.
        var freshClaims = await tokenPairIssuer.MergeExternalClaimsAsync(
            record.UserId,
            record.Claims.GetValueOrDefault(ReaderAccountClaimConstants.ReaderAccountEmailClaimKey) ?? string.Empty,
            token);
        foreach (var kv in freshClaims)
            tokenRequest.Claims[kv.Key] = kv.Value;

        var result = await requestClient.GetResponse<DataResult<UserTokenPairWithPayloadGenerated>>(
            tokenRequest, timeout: RequestTimeout.After(m: 1));

        if (!result.Message.IsSuccess || result.Message.Value is default(UserTokenPairWithPayloadGenerated) || string.IsNullOrWhiteSpace(result.Message.Value.AccessToken))
        {
            return ReaderTokenRefreshFailedError<RefreshReaderAccountTokenResultDto>.Create(
                "Unable to refresh token.");
        }

        var newPair = result.Message.Value;
        context.NewPair = newPair;

        var db = redis.GetDatabase();

        // Rotate: delete old token record and store the new one.
        await db.KeyDeleteAsync(ReaderRefreshTokenConstants.RefreshTokenKey(refreshToken));

        var newRecord = new ReaderRefreshTokenRecord
        {
            UserId = record.UserId,
            // Persist the merged claims (base + fresh provider claims) so the
            // next rotation keeps the refreshed claim set.
            Claims = new Dictionary<string, string>(tokenRequest.Claims, StringComparer.Ordinal),
            ExpiresAt = newPair.RefreshTokenExpiresAt
        };

        var newRecordKey = ReaderRefreshTokenConstants.RefreshTokenKey(newPair.RefreshToken);
        var userCurrentKey = ReaderRefreshTokenConstants.UserCurrentRefreshTokenKey(record.UserId);

        var ttl = newPair.RefreshTokenExpiresAt - DateTimeOffset.UtcNow;
        if (ttl <= TimeSpan.Zero)
            ttl = TimeSpan.FromMinutes(tokenReqOpts.Value.RefreshTokenValidityDurationInMinutes);

        await db.StringSetAsync(newRecordKey, JsonSerializer.Serialize(newRecord, InfrastructureSerializationContext.Default.ReaderRefreshTokenRecord), expiry: ttl);
        await db.StringSetAsync(userCurrentKey, newPair.RefreshToken, expiry: ttl);
        // Track the freshly minted access token (jti only) so rotation does
        // not leave an untracked, unrevocable token behind.
        if (!string.IsNullOrWhiteSpace(newPair.AccessTokenId))
        {
            await tokenRevocationRegistry.RegisterAsync(TokenKind.Reader, record.UserId,
                newPair.AccessTokenId, newPair.AccessTokenExpiresAt, token);
        }
        // Set cookies on response.
        var currentCookies = httpContextAccessor.HttpContext?.Response.Cookies;
        currentCookies?.Append(AuthCookieConstants.UserAccessTokenCookieName, newPair.AccessToken,
            new CookieOptions { MaxAge = TimeSpan.FromMinutes(tokenReqOpts.Value.AccessTokenValidityDurationInMinutes) });
        currentCookies?.Append(AuthCookieConstants.UserRefreshTokenCookieName, newPair.RefreshToken,
            new CookieOptions { MaxAge = TimeSpan.FromMinutes(tokenReqOpts.Value.RefreshTokenValidityDurationInMinutes) });

        return Maybe.Create(new RefreshReaderAccountTokenResultDto());
    }
}
