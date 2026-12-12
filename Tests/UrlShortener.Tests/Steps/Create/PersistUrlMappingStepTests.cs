using FluentAssertions;
using MaybeResults;
using NSubstitute;
using snowcoreBlog.Backend.UrlShortener.Context;
using snowcoreBlog.Backend.UrlShortener.Core.Entities.UrlShortener;
using snowcoreBlog.Backend.UrlShortener.Interfaces.Repositories.Marten;
using snowcoreBlog.Backend.UrlShortener.Options;
using snowcoreBlog.Backend.UrlShortener.Steps.Create;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.UrlShortener.Tests.Steps.Create;

public class PersistUrlMappingStepTests
{
    private readonly IUrlMappingRepository _repository = Substitute.For<IUrlMappingRepository>();
    private readonly PersistUrlMappingStep _step;

    public PersistUrlMappingStepTests()
    {
        _step = new PersistUrlMappingStep(_repository, Microsoft.Extensions.Options.Options.Create(new UrlShortenerOptions()));
    }

    private static Task<IMaybe<CreateShortUrlResult>> Next(CreateShortUrlContext context, CancellationToken token = default) =>
        Task.FromResult(Maybe.Create(new CreateShortUrlResult()));

    [Fact]
    public async Task InvokeAsync_NoExistingMapping_PersistsNewActiveMapping()
    {
        // Arrange
        var context = new CreateShortUrlContext(new CreateShortUrlRequest { OriginalUrl = "https://localhost/some-target" })
        {
            Code = "abcd123"
        };
        _repository
            .AddOrUpdateAsync(Arg.Any<UrlMappingEntity>(), Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(callInfo => callInfo.ArgAt<UrlMappingEntity>(0));

        // Act
        await _step.InvokeAsync(context, Next, TestContext.Current.CancellationToken);

        // Assert
        context.Mapping.Should().NotBe(default(UrlMappingEntity));
        context.Mapping!.IsActive.Should().BeTrue();
        await _repository.Received(1).AddOrUpdateAsync(
            Arg.Is<UrlMappingEntity>(e => e.Code == "abcd123" && e.OriginalUrl == "https://localhost/some-target"),
            Arg.Any<Guid>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task InvokeAsync_ExistingMappingResolvedUpstream_DoesNotPersistAnything()
    {
        // Arrange
        var existing = new UrlMappingEntity { Id = Guid.NewGuid(), Code = "existing", OriginalUrl = "https://localhost/some-target", CreatedAt = DateTime.UtcNow, IsActive = true };
        var context = new CreateShortUrlContext(new CreateShortUrlRequest { OriginalUrl = "https://localhost/some-target" })
        {
            Mapping = existing
        };

        // Act
        await _step.InvokeAsync(context, Next, TestContext.Current.CancellationToken);

        // Assert
        context.Mapping.Should().BeSameAs(existing);
        await _repository.DidNotReceiveWithAnyArgs().AddOrUpdateAsync(default!, default, default, TestContext.Current.CancellationToken);
    }
}
