namespace snowcoreBlog.Backend.UrlShortener.Core.Contracts;

/// <summary>Success payload of the <see cref="EnsureShortUrl"/> request (wrapped in DataResult by the consumer).</summary>
public sealed record EnsureShortUrlResult
{
    public required string ShortUrl { get; init; } = string.Empty;
}
