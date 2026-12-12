namespace snowcoreBlog.Backend.UrlShortener.Core.Contracts;

/// <summary>
/// Request/response contract: ensure an active short URL exists for an original
/// URL. Idempotent — an existing active mapping for the target URL is returned
/// instead of minting a new code. Plain mappings never expire.
/// </summary>
public sealed record EnsureShortUrl
{
    public required string OriginalUrl { get; init; } = string.Empty;
}
