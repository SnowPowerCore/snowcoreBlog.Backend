namespace snowcoreBlog.Backend.AspireYarpGateway.Core.Contracts;

public sealed record UserTokenPairWithPayloadGenerated
{
    public required string AccessToken { get; init; }

    /// <summary>
    /// The random <c>jti</c> identifier embedded in the access token, used by
    /// the revocation registry. Optional so older producers remain compatible.
    /// </summary>
    public string? AccessTokenId { get; init; }

    public required DateTimeOffset AccessTokenExpiresAt { get; init; }

    public required string RefreshToken { get; init; }

    public required DateTimeOffset RefreshTokenExpiresAt { get; init; }
}