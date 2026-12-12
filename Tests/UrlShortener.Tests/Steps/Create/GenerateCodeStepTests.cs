using FluentAssertions;
using MaybeResults;
using snowcoreBlog.Backend.UrlShortener.Context;
using snowcoreBlog.Backend.UrlShortener.Core.Entities.UrlShortener;
using snowcoreBlog.Backend.UrlShortener.Steps.Create;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.UrlShortener.Tests.Steps.Create;

public class GenerateCodeStepTests
{
    private readonly GenerateCodeStep _step = new();

    private static Task<IMaybe<CreateShortUrlResult>> Next(CreateShortUrlContext context, CancellationToken token = default) =>
        Task.FromResult(Maybe.Create(new CreateShortUrlResult()));

    [Fact]
    public async Task InvokeAsync_NoExistingMapping_GeneratesSevenCharacterCode()
    {
        // Arrange
        var context = new CreateShortUrlContext(new CreateShortUrlRequest { OriginalUrl = "https://localhost/some-target" });

        // Act
        await _step.InvokeAsync(context, Next, TestContext.Current.CancellationToken);

        // Assert
        context.Code.Should().HaveLength(7);
        context.Code.Should().Match(code => code!.All(c => char.IsAsciiLetterOrDigit(c)));
    }

    [Fact]
    public async Task InvokeAsync_ExistingMappingResolvedUpstream_KeepsCodeUnset()
    {
        // Arrange — the dedup step resolved an existing mapping; no new code may be minted.
        var context = new CreateShortUrlContext(new CreateShortUrlRequest { OriginalUrl = "https://localhost/some-target" })
        {
            Mapping = new UrlMappingEntity { Id = Guid.NewGuid(), Code = "existing", OriginalUrl = "https://localhost/some-target", CreatedAt = DateTime.UtcNow, IsActive = true }
        };

        // Act
        await _step.InvokeAsync(context, Next, TestContext.Current.CancellationToken);

        // Assert
        context.Code.Should().BeNull();
    }
}
