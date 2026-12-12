namespace snowcoreBlog.Backend.Shared.Core.Tokens;

/// <summary>
/// Non-secret metadata of one live access token as tracked by the
/// revocation registry. Contains no token material.
/// </summary>
public sealed record ManagedTokenRecord
{
    public required TokenKind Kind { get; init; }

    public required Guid UserId { get; init; }

    /// <summary>The random <c>jti</c> identifier carried inside the JWT.</summary>
    public required string TokenId { get; init; }

    public required DateTimeOffset ExpiresAtUtc { get; init; }
}
