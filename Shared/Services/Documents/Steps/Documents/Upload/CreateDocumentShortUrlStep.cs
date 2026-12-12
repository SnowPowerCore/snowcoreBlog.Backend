using MassTransit;
using MaybeResults;
using Microsoft.Extensions.Options;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.Documents.Context;
using snowcoreBlog.Backend.Documents.Delegates;
using snowcoreBlog.Backend.Documents.Extensions;
using snowcoreBlog.Backend.Documents.Options;
using snowcoreBlog.Backend.UrlShortener.Core.Contracts;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Utilities.DataResult;

namespace snowcoreBlog.Backend.Documents.Steps.Documents.Upload;

/// <summary>
/// Backend-orchestrated short-linking: asks the UrlShortener service (MassTransit
/// request/response) for a stable, never-expiring short URL of the document's
/// download URL. Idempotent on both sides — the document dedup upstream plus the
/// UrlShortener dedup by target URL mean repeated uploads of the same content
/// always return the same short URL. Failures fail the whole upload so callers
/// never receive a document without its short link.
/// </summary>
public sealed class CreateDocumentShortUrlStep(
    IOptions<DocumentsOptions> options,
    IRequestClient<EnsureShortUrl> shortUrlClient) : IStep<UploadDocumentDelegate, UploadDocumentContext, IMaybe<DocumentDto>>
{
    public async Task<IMaybe<DocumentDto>> InvokeAsync(UploadDocumentContext context, UploadDocumentDelegate next, CancellationToken token = default)
    {
        var document = context.Document
            ?? throw new InvalidOperationException("Upload pipeline finished without a document record.");

        var downloadUrl = DocumentUrlBuilder.BuildDownloadUrl(options.Value.PublicBaseUrl, document.Id);

        try
        {
            var response = await shortUrlClient.GetResponse<DataResult<EnsureShortUrlResult>>(
                new EnsureShortUrl { OriginalUrl = downloadUrl },
                timeout: RequestTimeout.After(m: 1),
                cancellationToken: token);

            if (!response.Message.IsSuccess || string.IsNullOrWhiteSpace(response.Message.Value?.ShortUrl))
            {
                return DocumentUploadError<DocumentDto>.Create(
                    "Short URL creation failed for the uploaded document.",
                    response.Message.Errors);
            }

            context.ShortUrl = response.Message.Value.ShortUrl;
        }
        catch (RequestTimeoutException ex)
        {
            return DocumentUploadError<DocumentDto>.Create($"Short URL creation timed out: {ex.Message}");
        }

        return await next(context, token);
    }
}
