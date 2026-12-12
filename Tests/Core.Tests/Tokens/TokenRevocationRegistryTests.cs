using FluentAssertions;
using NSubstitute;
using snowcoreBlog.Backend.Shared.Core.Constants;
using snowcoreBlog.Backend.Shared.Core.Tokens;
using StackExchange.Redis;

namespace snowcoreBlog.Backend.Shared.Core.Tests.Tokens;

public sealed class TokenRevocationRegistryTests
{
    private const string UserIdString = "3f2504e04f8941d39a0c0305e82c3301";
    private static readonly Guid UserId = new("3f2504e0-4f89-41d3-9a0c-0305e82c3301");
    private const string TokenId = "abc123";
    private const string ReaderMember = $"reader:{UserIdString}:{TokenId}";

    private readonly IConnectionMultiplexer _redis = Substitute.For<IConnectionMultiplexer>();
    private readonly IDatabase _db = Substitute.For<IDatabase>();

    public TokenRevocationRegistryTests()
    {
        _redis.GetDatabase().Returns(_db);
    }

    private static DateTimeOffset FutureExpiry() => DateTimeOffset.UtcNow.AddMinutes(30);

    [Fact]
    public async Task RegisterAsync_WithEmptyTokenId_DoesNotTouchRedis()
    {
        // Arrange
        var registry = new TokenRevocationRegistry(_redis);

        // Act
        await registry.RegisterAsync(TokenKind.Reader, UserId, string.Empty, FutureExpiry());

        // Assert
        await _db.DidNotReceiveWithAnyArgs().SortedSetAddAsync(default, default, default, (SortedSetWhen)default, default);
        await _db.DidNotReceiveWithAnyArgs().StringSetAsync(default, default, default, default, default);
    }

    [Fact]
    public async Task RegisterAsync_WithPastExpiry_DoesNotTouchRedis()
    {
        // Arrange
        var registry = new TokenRevocationRegistry(_redis);

        // Act
        await registry.RegisterAsync(TokenKind.Reader, UserId, TokenId, DateTimeOffset.UtcNow.AddMinutes(-5));

        // Assert
        await _db.DidNotReceiveWithAnyArgs().SortedSetAddAsync(default, default, default);
    }

    [Fact]
    public async Task RegisterAsync_PersistsLiveMemberAndOwnerKey()
    {
        // Arrange
        var registry = new TokenRevocationRegistry(_redis);
        var expiresAt = FutureExpiry();

        // Act
        await registry.RegisterAsync(TokenKind.Reader, UserId, TokenId, expiresAt);

        // Assert
        await _db.Received(1).SortedSetAddAsync(
            TokenRevocationConstants.LiveTokensSetKey,
            ReaderMember,
            expiresAt.ToUnixTimeSeconds(),
            Arg.Any<SortedSetWhen>(), Arg.Any<CommandFlags>());
        await _db.Received(1).StringSetAsync(
            TokenRevocationConstants.TokenOwnerKey(TokenId),
            ReaderMember,
            Arg.Any<Expiration>(), Arg.Any<ValueCondition>(), Arg.Any<CommandFlags>());
    }

    [Fact]
    public async Task IsRevokedAsync_WithEmptyTokenId_ReturnsFalseWithoutLookup()
    {
        // Arrange
        var registry = new TokenRevocationRegistry(_redis);

        // Act
        var revoked = await registry.IsRevokedAsync(string.Empty);

        // Assert
        revoked.Should().BeFalse();
        await _db.DidNotReceiveWithAnyArgs().KeyExistsAsync((RedisKey)default, default);
    }

    [Fact]
    public async Task IsRevokedAsync_WhenMarkerKeyExists_ReturnsTrue()
    {
        // Arrange
        var registry = new TokenRevocationRegistry(_redis);
        _db.KeyExistsAsync(TokenRevocationConstants.TokenRevokedKey(TokenId), Arg.Any<CommandFlags>())
            .Returns(true);

        // Act
        var revoked = await registry.IsRevokedAsync(TokenId);

        // Assert
        revoked.Should().BeTrue();
    }

    [Fact]
    public async Task RevokeAsync_WhenOwnerMissing_ReturnsZero()
    {
        // Arrange
        var registry = new TokenRevocationRegistry(_redis);
        _db.StringGetAsync(TokenRevocationConstants.TokenOwnerKey(TokenId), Arg.Any<CommandFlags>())
            .Returns(RedisValue.Null);

        // Act
        var revoked = await registry.RevokeAsync(TokenId);

        // Assert
        revoked.Should().Be(0);
        await _db.DidNotReceiveWithAnyArgs().StringSetAsync(default, default, default, default, default);
    }

    [Fact]
    public async Task RevokeAsync_WhenTokenIsLive_PlacesMarkerAndCleansRegistry()
    {
        // Arrange
        var registry = new TokenRevocationRegistry(_redis);
        var expiry = FutureExpiry();
        _db.StringGetAsync(TokenRevocationConstants.TokenOwnerKey(TokenId), Arg.Any<CommandFlags>())
            .Returns(ReaderMember);
        _db.SortedSetScoreAsync(TokenRevocationConstants.LiveTokensSetKey, ReaderMember, Arg.Any<CommandFlags>())
            .Returns(expiry.ToUnixTimeSeconds());

        // Act
        var revoked = await registry.RevokeAsync(TokenId);

        // Assert
        revoked.Should().Be(1);
        await _db.Received(1).StringSetAsync(
            TokenRevocationConstants.TokenRevokedKey(TokenId),
            "1",
            Arg.Any<Expiration>(), Arg.Any<ValueCondition>(), Arg.Any<CommandFlags>());
        await _db.Received(1).SortedSetRemoveAsync(TokenRevocationConstants.LiveTokensSetKey, ReaderMember, Arg.Any<CommandFlags>());
        await _db.Received(1).KeyDeleteAsync(TokenRevocationConstants.TokenOwnerKey(TokenId), Arg.Any<CommandFlags>());
    }

    [Fact]
    public async Task RevokeAsync_WhenLiveEntryAlreadyExpired_DeletesStaleOwnerAndReturnsZero()
    {
        // Arrange
        var registry = new TokenRevocationRegistry(_redis);
        _db.StringGetAsync(TokenRevocationConstants.TokenOwnerKey(TokenId), Arg.Any<CommandFlags>())
            .Returns(ReaderMember);
        _db.SortedSetScoreAsync(TokenRevocationConstants.LiveTokensSetKey, ReaderMember, Arg.Any<CommandFlags>())
            .Returns((double?)null);

        // Act
        var revoked = await registry.RevokeAsync(TokenId);

        // Assert
        revoked.Should().Be(0);
        await _db.DidNotReceiveWithAnyArgs().StringSetAsync(default, default, default, default, default);
        await _db.Received(1).KeyDeleteAsync(TokenRevocationConstants.TokenOwnerKey(TokenId), Arg.Any<CommandFlags>());
    }

    [Fact]
    public async Task RevokeUserAsync_RevokesOnlyMembersOfTargetUser()
    {
        // Arrange
        var registry = new TokenRevocationRegistry(_redis);
        var expiry = FutureExpiry();
        var otherMember = $"reader:{Guid.NewGuid():N}:other456";

        _db.SortedSetRangeByScoreAsync(
                TokenRevocationConstants.LiveTokensSetKey,
                Arg.Any<double>(), Arg.Any<double>())
            .Returns(new RedisValue[] { ReaderMember, otherMember });
        _db.SortedSetScoreAsync(TokenRevocationConstants.LiveTokensSetKey, ReaderMember, Arg.Any<CommandFlags>())
            .Returns(expiry.ToUnixTimeSeconds());

        // Act
        var revoked = await registry.RevokeUserAsync(TokenKind.Reader, UserId);

        // Assert
        revoked.Should().Be(1);
        await _db.Received(1).SortedSetRemoveAsync(TokenRevocationConstants.LiveTokensSetKey, ReaderMember, Arg.Any<CommandFlags>());
        await _db.DidNotReceive().SortedSetRemoveAsync(TokenRevocationConstants.LiveTokensSetKey, otherMember, Arg.Any<CommandFlags>());
    }

    [Fact]
    public async Task ListAsync_ParsesMembersAndFiltersByKind()
    {
        // Arrange
        var registry = new TokenRevocationRegistry(_redis);
        var expiry = FutureExpiry();
        var adminTokenId = "admin789";
        var adminUserId = Guid.NewGuid();
        var adminMember = $"admin:{adminUserId:N}:{adminTokenId}";

        _db.SortedSetRangeByScoreWithScoresAsync(
                TokenRevocationConstants.LiveTokensSetKey,
                Arg.Any<double>(), Arg.Any<double>(),
                Arg.Any<Exclude>(), Arg.Any<Order>(), Arg.Any<long>(), Arg.Any<long>(), Arg.Any<CommandFlags>())
            .Returns(new[]
            {
                new SortedSetEntry(ReaderMember, expiry.ToUnixTimeSeconds()),
                new SortedSetEntry(adminMember, expiry.ToUnixTimeSeconds())
            });

        // Act
        var records = await registry.ListAsync(TokenKind.Reader, null, 0, 100);

        // Assert
        records.Should().ContainSingle();
        records[0].Kind.Should().Be(TokenKind.Reader);
        records[0].UserId.Should().Be(UserId);
        records[0].TokenId.Should().Be(TokenId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("noseparator")]
    [InlineData("reader:{UserId}:")]
    [InlineData(":not-a-guid:token")]
    public void TryParseLiveTokenMember_WithMalformedMember_ReturnsFalse(string member)
    {
        // Arrange & Act
        var parsed = TokenRevocationConstants.TryParseLiveTokenMember(member, out _, out _, out _);

        // Assert
        parsed.Should().BeFalse();
    }

    [Fact]
    public void TryParseLiveTokenMember_WithValidMember_ReturnsParts()
    {
        // Arrange & Act
        var parsed = TokenRevocationConstants.TryParseLiveTokenMember(
            $"admin:{UserIdString}:{TokenId}", out var kind, out var userId, out var tokenId);

        // Assert
        parsed.Should().BeTrue();
        kind.Should().Be(TokenRevocationConstants.AdminKind);
        userId.Should().Be(UserId);
        tokenId.Should().Be(TokenId);
    }

    [Fact]
    public async Task ListAsync_CleansExpiredMembersBeforeReading()
    {
        // Arrange
        var registry = new TokenRevocationRegistry(_redis);
        _db.SortedSetRangeByScoreWithScoresAsync(
                Arg.Any<RedisKey>(), Arg.Any<double>(), Arg.Any<double>(),
                Arg.Any<Exclude>(), Arg.Any<Order>(), Arg.Any<long>(), Arg.Any<long>(), Arg.Any<CommandFlags>())
            .Returns(Array.Empty<SortedSetEntry>());

        // Act
        await registry.ListAsync();

        // Assert
        await _db.Received(1).SortedSetRemoveRangeByScoreAsync(
            TokenRevocationConstants.LiveTokensSetKey,
            -1, Arg.Is<double>(v => v > 0),
            Arg.Any<Exclude>(), Arg.Any<CommandFlags>());
    }
}
