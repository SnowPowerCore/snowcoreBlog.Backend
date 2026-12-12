using System.Security.Claims;
using FluentValidation;
using MassTransit;
using MaybeResults;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using snowcoreBlog.Backend.AspireYarpGateway.Constants;
using snowcoreBlog.Backend.AspireYarpGateway.Core.Contracts;
using snowcoreBlog.Backend.AspireYarpGateway.Options;
using snowcoreBlog.Backend.AspireYarpGateway.Utilities;
using snowcoreBlog.PublicApi.Utilities.DataResult;

namespace snowcoreBlog.Backend.AspireYarpGateway.Features;

/// <summary>
/// It is assumed that this consumer can only be called after all the authentication/authorization
/// checks have successfully passed in an invoker microservice and we're ready to serve a new token.
/// <para/>
/// This consumer doesn't do any additional business logic checks but executes a simple request data
/// validation.
/// </summary>
public class GetUserTokenPairWithPayloadConsumer(IValidator<GetUserTokenPairWithPayload> validator,
                                           IOptions<SecuritySigningOptions> securitySigningOpts) : IConsumer<GetUserTokenPairWithPayload>
{
    private readonly SecuritySigningOptions _currentSecuritySigningOptions = securitySigningOpts.Value;

    public async Task Consume(ConsumeContext<GetUserTokenPairWithPayload> context)
    {
        var request = context.Message;
        var result = await validator.ValidateAsync(request, context.CancellationToken);
        if (!result.IsValid)
        {
            await context.RespondAsync(
                new DataResult<UserTokenPairWithPayloadGenerated>(
                    Errors: result.Errors.Select(e => new NoneDetail(e.PropertyName, e.ErrorMessage)).ToList()));
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var accessTokenExpiresAt = now.AddMinutes(request.AccessTokenValidityDurationInMinutes).UtcDateTime;
        var refreshTokenExpiresAt = now.AddMinutes(request.RefreshTokenValidityDurationInMinutes).UtcDateTime;

        // Random per-token identifier: the only token-derived data ever stored
        // server-side (revocation registry) — the token itself is never kept.
        var accessTokenId = Guid.NewGuid().ToString("N");

        await context.RespondAsync(new DataResult<UserTokenPairWithPayloadGenerated>(new()
        {
            AccessToken = JwtTokenCreator.CreateToken(jwt =>
            {
                jwt.Issuer = SecurityConstants.UserIssuer;
                jwt.SigningKey = _currentSecuritySigningOptions.User.SigningKey;
                jwt.SigningStyle = _currentSecuritySigningOptions.User.SigningStyle;
                jwt.SigningAlgorithm = _currentSecuritySigningOptions.User.SigningAlgorithm;
                jwt.KeyIsPemEncoded = _currentSecuritySigningOptions.User.KeyIsPemEncoded;
                jwt.ExpireAt = accessTokenExpiresAt;
                jwt.User.Claims.Add(new Claim(JwtRegisteredClaimNames.Jti, accessTokenId));
                jwt.User.Permissions.AddRange(request.Permissions);
                jwt.User.Roles.AddRange(request.Roles);
                jwt.User.Claims.AddRange(request.Claims.Select(x => new Claim(x.Key, x.Value)));
            }),
            AccessTokenId = accessTokenId,
            AccessTokenExpiresAt = accessTokenExpiresAt,
            RefreshToken = Guid.NewGuid().ToString("N"),
            RefreshTokenExpiresAt = refreshTokenExpiresAt
        }));
    }
}