using FluentAssertions;
using MaybeResults;
using NSubstitute;
using snowcoreBlog.Backend.UrlShortener.Context;
using snowcoreBlog.Backend.UrlShortener.Core.Entities.UrlShortener;
using snowcoreBlog.Backend.UrlShortener.Interfaces.Repositories.Marten;
using snowcoreBlog.Backend.UrlShortener.Steps.Create;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.UrlShortener.Tests.Steps.Create;

public class ResolveExistingMappingStepTests
{
    private readonly IUrlMappingRepository _repository;
    private readonly ResolveExistingMappingStep _step;

    public ResolveExistingMappingStepTests()
    {
        _repository = Substitute.For<IUrlMappingRepository>();
        _step = new ResolveExistingMappingStep(_repository);
    }

    private static CreateShortUrlContext CreateContext(string originalUrl = "https://localhost/api/documents/download/9f8d3e01-1a2b-4c3d-8e4f-5a6b7c8d9e0f") =>
        new(new CreateShortUrlRequest { OriginalUrl = originalUrl });

    private static Task<IMaybe<CreateShortUrlResult>> Next(CreateShortUrlContext context, CancellationToken token = default) =>
        Task.FromResult(Maybe.Create(new CreateShortUrlResult()));

    private static UrlMappingEntity CreateMapping(string originalUrl) => new()
    {
        Id = Guid.NewGuid(),
        Code = "abcd123",
        OriginalUrl = originalUrl,
        CreatedAt = DateTime.UtcNow,
        IsActive = true
    };

    [Fact]
    public async Task InvokeAsync_ActiveMappingExistsForOriginalUrl_SetsMappingOnContext()
    {
        // Arrange
        var context = CreateContext();
        var existing = CreateMapping(context.Request.OriginalUrl);
        _repository.GetActiveByOriginalUrlAsync(context.Request.OriginalUrl, Arg.Any<CancellationToken>())
            .Returns(existing);

        // Act
        await _step.InvokeAsync(context, Next, TestContext.Current.CancellationToken);

        // Assert
        context.Mapping.Should().BeSameAs(existing);
    }

    [Fact]
    public async Task InvokeAsync_NoMappingForOriginalUrl_LeavesMappingUnset()
    {
        // Arrange
        var context = CreateContext();
        _repository.GetActiveByOriginalUrlAsync(context.Request.OriginalUrl, Arg.Any<CancellationToken>())
            .Returns((UrlMappingEntity?)null);

        // Act
        await _step.InvokeAsync(context, Next, TestContext.Current.CancellationToken);

        // Assert
        context.Mapping.Should().Be(default(UrlMappingEntity));
    }

    [Fact]
    public async Task InvokeAsync_Always_CallsNext()
    {
        // Arrange
        var context = CreateContext();
        _repository.GetActiveByOriginalUrlAsync(context.Request.OriginalUrl, Arg.Any<CancellationToken>())
            .Returns((UrlMappingEntity?)null);
        var nextCalled = false;
        Task<IMaybe<CreateShortUrlResult>> Next(CreateShortUrlContext ctx, CancellationToken token = default)
        {
            nextCalled = true;
            return Task.FromResult(Maybe.Create(new CreateShortUrlResult()));
        }

        // Act
        await _step.InvokeAsync(context, Next, TestContext.Current.CancellationToken);

        // Assert
        nextCalled.Should().BeTrue();
        await _repository.Received(1).GetActiveByOriginalUrlAsync(context.Request.OriginalUrl, Arg.Any<CancellationToken>());
    }
}
