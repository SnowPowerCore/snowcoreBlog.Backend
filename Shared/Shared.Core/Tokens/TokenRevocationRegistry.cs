using snowcoreBlog.Backend.Shared.Core.Constants;
using StackExchange.Redis;

namespace snowcoreBlog.Backend.Shared.Core.Tokens;

/// <summary>
/// Tracks live access tokens and revocation decisions in Redis WITHOUT ever
/// storing token material: only the random <c>jti</c> identifier and non-secret
/// metadata (kind, user id, expiry). Gateway <c>OnTokenValidated</c> handlers
/// consult <see cref="IsRevokedAsync"/>; admin tooling uses the list/revoke
/// operations. All expiry state is TTL-bound to the token lifetime, so the
/// registry self-cleans and revoked markers vanish with the tokens they cover.
/// </summary>
public sealed class TokenRevocationRegistry(IConnectionMultiplexer redis)
{
    public async Task RegisterAsync(TokenKind kind, Guid userId, string tokenId,
        DateTimeOffset expiresAtUtc, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(tokenId) || userId == Guid.Empty)
            return;

        var now = DateTimeOffset.UtcNow;
        if (expiresAtUtc <= now)
            return;

        var db = redis.GetDatabase();
        var kindString = ToKindString(kind);
        var member = TokenRevocationConstants.LiveTokenMember(kindString, userId, tokenId);

        // Lazy cleanup: drop expired members so the live set only holds active tokens.
        await db.SortedSetRemoveRangeByScoreAsync(TokenRevocationConstants.LiveTokensSetKey,
            -1, now.ToUnixTimeSeconds()).WaitAsync(token);

        await db.SortedSetAddAsync(TokenRevocationConstants.LiveTokensSetKey, member,
            expiresAtUtc.ToUnixTimeSeconds()).WaitAsync(token);
        await db.StringSetAsync(TokenRevocationConstants.TokenOwnerKey(tokenId), member,
            expiresAtUtc - now).WaitAsync(token);
    }

    /// <summary>True when the token id carries an active revocation marker.</summary>
    public async Task<bool> IsRevokedAsync(string tokenId, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(tokenId))
            return false;

        var db = redis.GetDatabase();
        return await db.KeyExistsAsync(TokenRevocationConstants.TokenRevokedKey(tokenId)).WaitAsync(token);
    }

    /// <summary>
    /// Revokes a single access token. Returns 1 when the token was live and got
    /// revoked, 0 when the id is unknown or already expired/revoked.
    /// </summary>
    public async Task<int> RevokeAsync(string tokenId, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(tokenId))
            return 0;

        var db = redis.GetDatabase();
        var ownerKey = TokenRevocationConstants.TokenOwnerKey(tokenId);
        var member = await db.StringGetAsync(ownerKey).WaitAsync(token);
        if (!member.HasValue)
            return 0;

        return await RevokeMemberAsync(db, member.ToString(), token);
    }

    /// <summary>
    /// Revokes every live access token of one user (kind-scoped). Returns the
    /// number of tokens revoked.
    /// </summary>
    public async Task<int> RevokeUserAsync(TokenKind kind, Guid userId, CancellationToken token = default)
    {
        if (userId == Guid.Empty)
            return 0;

        var db = redis.GetDatabase();
        var prefix = $"{ToKindString(kind)}:{userId:N}:";
        var now = DateTimeOffset.UtcNow;

        var members = await db.SortedSetRangeByScoreAsync(TokenRevocationConstants.LiveTokensSetKey,
            now.ToUnixTimeSeconds(), double.PositiveInfinity).WaitAsync(token);

        var revoked = 0;
        foreach (var memberValue in members)
        {
            var member = memberValue.ToString();
            if (!member.StartsWith(prefix, StringComparison.Ordinal))
                continue;

            revoked += await RevokeMemberAsync(db, member, token);
        }

        return revoked;
    }

    /// <summary>
    /// Lists live tokens (earliest expiry first), optionally filtered by kind
    /// and/or user, paged. Expired members are lazily cleaned on every call.
    /// </summary>
    public async Task<IReadOnlyList<ManagedTokenRecord>> ListAsync(TokenKind? kind = null,
        Guid? userId = null, int skip = 0, int take = 100, CancellationToken token = default)
    {
        var db = redis.GetDatabase();
        var now = DateTimeOffset.UtcNow;

        // Lazy cleanup of expired members.
        await db.SortedSetRemoveRangeByScoreAsync(TokenRevocationConstants.LiveTokensSetKey,
            -1, now.ToUnixTimeSeconds()).WaitAsync(token);

        var entries = await db.SortedSetRangeByScoreWithScoresAsync(
            TokenRevocationConstants.LiveTokensSetKey,
            now.ToUnixTimeSeconds(), double.PositiveInfinity,
            skip: Math.Max(0, skip), take: take <= 0 ? 100 : take,
            order: Order.Ascending).WaitAsync(token);

        var kindString = kind.HasValue ? ToKindString(kind.Value) : null;
        var userIdPrefix = userId.HasValue ? $"{userId.Value:N}:" : null;

        var records = new List<ManagedTokenRecord>(entries.Length);
        foreach (var entry in entries)
        {
            var member = entry.Element.ToString();
            if (!TokenRevocationConstants.TryParseLiveTokenMember(member, out var memberKind, out var memberUserId, out var memberTokenId))
                continue;

            if (kindString is not null && !string.Equals(memberKind, kindString, StringComparison.Ordinal))
                continue;

            if (userIdPrefix is not null && !member.StartsWith($"{memberKind}:{userIdPrefix}", StringComparison.Ordinal))
                continue;

            records.Add(new ManagedTokenRecord
            {
                Kind = ParseKind(memberKind),
                UserId = memberUserId,
                TokenId = memberTokenId,
                ExpiresAtUtc = DateTimeOffset.FromUnixTimeSeconds((long)entry.Score)
            });
        }

        return records;
    }

    private async Task<int> RevokeMemberAsync(IDatabase db, string member, CancellationToken token)
    {
        if (!TokenRevocationConstants.TryParseLiveTokenMember(member, out _, out _, out var tokenId))
            return 0;

        var now = DateTimeOffset.UtcNow;
        var score = await db.SortedSetScoreAsync(TokenRevocationConstants.LiveTokensSetKey, member).WaitAsync(token);
        if (!score.HasValue)
        {
            // Live-set entry already gone (expired) — drop the stale owner and bail out.
            await db.KeyDeleteAsync(TokenRevocationConstants.TokenOwnerKey(tokenId)).WaitAsync(token);
            return 0;
        }

        var expiresAtUtc = DateTimeOffset.FromUnixTimeSeconds((long)score.Value);
        var ttl = expiresAtUtc - now;
        if (ttl <= TimeSpan.Zero)
        {
            await db.SortedSetRemoveAsync(TokenRevocationConstants.LiveTokensSetKey, member).WaitAsync(token);
            await db.KeyDeleteAsync(TokenRevocationConstants.TokenOwnerKey(tokenId)).WaitAsync(token);
            return 0;
        }

        // The revocation marker must outlive the token by exactly its remaining
        // lifetime: afterwards the JWT fails lifetime validation anyway.
        await db.StringSetAsync(TokenRevocationConstants.TokenRevokedKey(tokenId), "1",
            expiry: ttl).WaitAsync(token);
        await db.SortedSetRemoveAsync(TokenRevocationConstants.LiveTokensSetKey, member).WaitAsync(token);
        await db.KeyDeleteAsync(TokenRevocationConstants.TokenOwnerKey(tokenId)).WaitAsync(token);

        return 1;
    }

    public static string ToKindString(TokenKind kind) => kind switch
    {
        TokenKind.Admin => TokenRevocationConstants.AdminKind,
        _ => TokenRevocationConstants.ReaderKind
    };

    public static TokenKind ParseKind(string kindString) =>
        string.Equals(kindString, TokenRevocationConstants.AdminKind, StringComparison.Ordinal)
            ? TokenKind.Admin
            : TokenKind.Reader;
}
