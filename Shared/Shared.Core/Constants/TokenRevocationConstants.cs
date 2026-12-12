namespace snowcoreBlog.Backend.Shared.Core.Constants;

/// <summary>
/// Redis keyspace for JWT revocation. Access tokens are NEVER stored (neither
/// raw nor hashed): only their random <c>jti</c> identifier plus non-secret
/// metadata (kind, user id, expiry) is tracked so a validated token can be
/// matched against a revocation decision at the gateway.
/// <para/>
/// Key families:
/// <list type="bullet">
/// <item><c>tokens-live</c> — global sorted set; member <c>{kind}:{userId:N}:{jti}</c>,
/// score = expiry unix seconds. Lazy-cleaned of expired members on every access.</item>
/// <item><c>token-owner:{jti}</c> — owner string for O(1) member lookup on single-token
/// revocation; TTL = token lifetime.</item>
/// <item><c>token-revoked:{jti}</c> — presence marks the token revoked; TTL = remaining
/// token lifetime, so revoked markers self-expire with the tokens they cover.</item>
/// </list>
/// </summary>
public static class TokenRevocationConstants
{
    public const string LiveTokensSetKey = "tokens-live";

    public const string TokenOwnerKeyPrefix = "token-owner:";

    public const string TokenRevokedKeyPrefix = "token-revoked:";

    /// <summary>Token kinds tracked in the revocation registry.</summary>
    public const string ReaderKind = "reader";

    public const string AdminKind = "admin";

    public static string TokenOwnerKey(string tokenId) => $"{TokenOwnerKeyPrefix}{tokenId}";

    public static string TokenRevokedKey(string tokenId) => $"{TokenRevokedKeyPrefix}{tokenId}";

    /// <summary>Composes the sorted-set member: <c>{kind}:{userId:N}:{jti}</c>.</summary>
    public static string LiveTokenMember(string kind, Guid userId, string tokenId) =>
        $"{kind}:{userId:N}:{tokenId}";

    /// <summary>
    /// Parses a sorted-set member composed by <see cref="LiveTokenMember"/>.
    /// Returns false when the member does not match the expected shape.
    /// </summary>
    public static bool TryParseLiveTokenMember(string member, out string kind, out Guid userId, out string tokenId)
    {
        kind = string.Empty;
        userId = Guid.Empty;
        tokenId = string.Empty;

        if (string.IsNullOrWhiteSpace(member))
            return false;

        var firstSeparator = member.IndexOf(':');
        if (firstSeparator <= 0 || firstSeparator >= member.Length - 1)
            return false;

        var secondSeparator = member.IndexOf(':', firstSeparator + 1);
        if (secondSeparator <= firstSeparator || secondSeparator >= member.Length - 1)
            return false;

        kind = member[..firstSeparator];
        if (!Guid.TryParseExact(member[(firstSeparator + 1)..secondSeparator], "N", out userId))
            return false;

        tokenId = member[(secondSeparator + 1)..];
        return !string.IsNullOrWhiteSpace(tokenId);
    }
}
