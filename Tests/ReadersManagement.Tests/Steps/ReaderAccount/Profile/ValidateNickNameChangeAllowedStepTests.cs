using FluentAssertions;
using MaybeResults;
using snowcoreBlog.Backend.ReadersManagement.Context;
using snowcoreBlog.Backend.ReadersManagement.Delegates;
using snowcoreBlog.Backend.ReadersManagement.Steps.ReaderAccount.Profile;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.ReadersManagement.Tests.Steps.ReaderAccount.Profile;

public class ValidateNickNameChangeAllowedStepTests
{
    private readonly ValidateNickNameChangeAllowedStep _sut = new();

    private static UpdateReaderProfileContext CreateContext(
        string currentNickName, DateTime? nickNameChangedAtUtc, string requestedNickName, bool skipCooldown = false)
    {
        var readerId = Guid.NewGuid();
        var context = new UpdateReaderProfileContext(readerId, new UpdateReaderProfileDto
        {
            NickName = requestedNickName
        }, skipNickNameCooldown: skipCooldown);
        context.Reader = new Core.Entities.Reader.ReaderEntity
        {
            Id = readerId,
            UserId = Guid.NewGuid(),
            NickName = currentNickName,
            NickNameChangedAtUtc = nickNameChangedAtUtc
        };
        return context;
    }

    private static UpdateReaderProfileDelegate Next =>
        (context, _) => Task.FromResult<IMaybe<ReaderProfileDto>>(
            Maybe.Create(new ReaderProfileDto { Id = context.ReaderId, UserId = context.Reader!.UserId }));

    [Fact]
    public async Task InvokeAsync_NickNameNeverChanged_CallsNext()
    {
        // Arrange
        var context = CreateContext("current-name", nickNameChangedAtUtc: null, "current-name");

        // Act
        var result = await _sut.InvokeAsync(context, Next);

        // Assert
        result.Should().BeAssignableTo<Some<ReaderProfileDto>>();
        context.NickNameChanged.Should().BeFalse();
    }

    [Fact]
    public async Task InvokeAsync_ChangedWithinCooldown_ReturnsRestrictedError()
    {
        // Arrange
        var context = CreateContext("current-name", DateTime.UtcNow.AddDays(-5), "new-name");

        // Act
        var result = await _sut.InvokeAsync(context, Next);

        // Assert
        result.Should().BeAssignableTo<INone<ReaderProfileDto>>();
        context.NickNameChanged.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_ChangedAfterCooldown_CallsNext()
    {
        // Arrange
        var context = CreateContext("current-name", DateTime.UtcNow.AddDays(-31), "new-name");

        // Act
        var result = await _sut.InvokeAsync(context, Next);

        // Assert
        result.Should().BeAssignableTo<Some<ReaderProfileDto>>();
    }

    [Fact]
    public async Task InvokeAsync_UnchangedNickNameInsideCooldownWindow_BypassesCooldown()
    {
        // Arrange — only editing other profile fields, nickname untouched.
        var context = CreateContext("current-name", DateTime.UtcNow.AddDays(-1), "current-name");

        // Act
        var result = await _sut.InvokeAsync(context, Next);

        // Assert
        result.Should().BeAssignableTo<Some<ReaderProfileDto>>();
        context.NickNameChanged.Should().BeFalse();
    }

    [Fact]
    public async Task InvokeAsync_SkipNickNameCooldown_ChangedWithinCooldown_CallsNext()
    {
        // Arrange — admin surface bypasses the cooldown.
        var context = CreateContext("current-name", DateTime.UtcNow.AddDays(-1), "new-name", skipCooldown: true);

        // Act
        var result = await _sut.InvokeAsync(context, Next);

        // Assert
        result.Should().BeAssignableTo<Some<ReaderProfileDto>>();
    }
}
