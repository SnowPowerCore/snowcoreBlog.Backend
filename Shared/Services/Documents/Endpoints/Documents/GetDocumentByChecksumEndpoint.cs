using System.Net;
using System.Net.Mime;
using FastEndpoints;
using MaybeResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using snowcoreBlog.Backend.Documents.Extensions;
using snowcoreBlog.Backend.Documents.Interfaces.Repositories.Marten;
using snowcoreBlog.Backend.Documents.Options;
using snowcoreBlog.Backend.Infrastructure.Utilities;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;

namespace snowcoreBlog.Backend.Documents.Endpoints.Documents;

/// <summary>
/// Resolves a document by its hex-encoded SHA-256 checksum. Clients holding
/// identical bytes use this to link the already-stored document instead of
/// re-uploading the content (the upload pipeline itself is dedup-aware too —
/// this endpoint just saves the transfer).
/// </summary>
public class GetDocumentByChecksumEndpoint : EndpointWithoutRequest<ApiResponse?>
{
    private const int Sha256HexLength = 64;

    public required IOptions<JsonOptions> JsonOptions { get; set; }

    public required IOptions<DocumentsOptions> DocumentsOptions { get; set; }

    public required IDocumentRepository DocumentRepository { get; set; }

    public override void Configure()
    {
        Get("by-checksum/{checksum}");
        Version(1);
        SerializerContext(DocumentsSerializationContext.Default);
        AllowAnonymous();
        Description(b => b
            .WithTags(ApiTagConstants.Documents)
            .Produces<ApiResponseForOpenApi<DocumentDto>>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .Produces<ApiResponse>((int)HttpStatusCode.NotFound, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var checksum = Route<string>("checksum") ?? string.Empty;
        if (!IsValidChecksum(checksum))
        {
            await Send.ResponseAsync(
                ErrorResponseUtilities.ApiResponseWithErrors(
                    ["Checksum must be a 64-character hex-encoded SHA-256 hash."],
                    (int)HttpStatusCode.BadRequest),
                (int)HttpStatusCode.BadRequest,
                ct);
            return;
        }

        var document = await DocumentRepository.GetByChecksumAsync(checksum.ToLowerInvariant(), ct);
        if (document is default(Core.Entities.Documents.DocumentEntity))
        {
            await Send.ResponseAsync(
                ErrorResponseUtilities.ApiResponseWithErrors(
                    [$"Document with checksum '{checksum}' was not found."],
                    (int)HttpStatusCode.NotFound),
                (int)HttpStatusCode.NotFound,
                ct);
            return;
        }

        var dto = document.ToDto();
        dto.DownloadUrl = DocumentUrlBuilder.BuildDownloadUrl(DocumentsOptions.Value.PublicBaseUrl, document.Id);

        var result = Maybe.Create(dto);

        await Send.ResponseAsync(
            result.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result.ToStatusCode(),
            ct);
    }

    private static bool IsValidChecksum(string checksum)
    {
        if (checksum.Length != Sha256HexLength)
        {
            return false;
        }

        foreach (var c in checksum.AsSpan())
        {
            if (!Uri.IsHexDigit(c))
            {
                return false;
            }
        }

        return true;
    }
}
