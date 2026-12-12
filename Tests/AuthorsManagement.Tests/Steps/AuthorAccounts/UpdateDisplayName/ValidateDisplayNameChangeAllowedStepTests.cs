using FluentAssertions;
using MaybeResults;
using snowcoreBlog.Backend.AuthorsManagement.Context;
using snowcoreBlog.Backend.AuthorsManagement.Delegates;
using snowcoreBlog.Backend.AuthorsManagement.Steps.AuthorAccounts.UpdateDisplayName;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.AuthorsManagement.Tests.Steps.AuthorAccounts.UpdateDisplayName;

public class ValidateDisplayNameChangeAllowedStepTests
{
    private readonly ValidateDisplayNameChangeAllowedStep _sut = new();

    private static UpdateAuthorDisplayNameContext CreateContext(
        string currentDisplayName, DateTime? displayNameChangedAtUtc, string requestedDisplayName, bool skipCooldown = false)
    {
        var authorId = Guid.NewGuid();
        var context = new UpdateAuthorDisplayNameContext(authorId, new UpdateAuthorDisplayNameDto
        {
            DisplayName = requestedDisplayName
        }, skipDisplayNameCooldown: skipCooldown);
        context.Author = new Core.Entities.Author.AuthorEntity
        {
            Id = authorId,
            UserId = Guid.NewGuid(),
            DisplayName = currentDisplayName,
            DisplayNameChangedAtUtc = displayNameChangedAtUtc
        };
        return context;
    }

    private static UpdateAuthorDisplayNameDelegate Next =>
        (context, _) => Task.FromResult<IMaybe<AuthorProfileDto>>(
            Maybe.Create(new AuthorProfileDto { Id = context.AuthorId, UserId = context.Author!.UserId }));

    [Fact]
    public async Task InvokeAsync_DisplayNameNeverChanged_CallsNext()
    {
        // Arrange
        var context = CreateContext("current-name", displayNameChangedAtUtc: null, "current-name");

        // Act
        var result = await _sut.InvokeAsync(context, Next);

        // Assert
        result.Should().BeAssignableTo<Some<AuthorProfileDto>>();
        context.DisplayNameChanged.Should().BeFalse();
    }

    [Fact]
    public async Task InvokeAsync_ChangedWithinCooldown_ReturnsRestrictedError()
    {
        // Arrange
        var context = CreateContext("current-name", DateTime.UtcNow.AddDays(-5), "new-name");

        // Act
        var result = await _sut.InvokeAsync(context, Next);

        // Assert
        result.Should().BeAssignableTo<INone<AuthorProfileDto>>();
        context.DisplayNameChanged.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_ChangedAfterCooldown_CallsNext()
    {
        // Arrange
        var context = CreateContext("current-name", DateTime.UtcNow.AddDays(-31), "new-name");

        // Act
        var result = await _sut.InvokeAsync(context, Next);

        // Assert
        result.Should().BeAssignableTo<Some<AuthorProfileDto>>();
    }

    [Fact]
    public async Task InvokeAsync_SkipDisplayNameCooldown_ChangedWithinCooldown_CallsNext()
    {
        // Arrange — admin surface bypasses the cooldown.
        var context = CreateContext("current-name", DateTime.UtcNow.AddDays(-1), "new-name", skipCooldown: true);

        // Act
        var result = await _sut.InvokeAsync(context, Next);

        // Assert
        result.Should().BeAssignableTo<Some<AuthorProfileDto>>();
    }
}
