using System.Net;
using System.Net.Mime;
using FastEndpoints;
using Marten;
using MaybeResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using snowcoreBlog.Backend.Articles.Constants;
using snowcoreBlog.Backend.Articles.Core.Entities.Article;
using snowcoreBlog.Backend.Articles.Steps.Articles.Shared;
using snowcoreBlog.Backend.Infrastructure.Utilities;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;
using StackExchange.Redis;

namespace snowcoreBlog.Backend.Articles.Endpoints.Articles.Admin;

/// <summary>
/// Admin: decides a submitted article. Approving publishes it immediately;
/// rejecting (comment required) clears the publication and returns the article
/// to the author for revision. NOT stepified — mirrors the publication flip.
/// </summary>
public class SetArticleReviewDecisionEndpoint : Endpoint<SetArticleReviewDecisionDto, ApiResponse?>
{
    public required IOptions<JsonOptions> JsonOptions { get; set; }

    public required IDocumentSession DocumentSession { get; set; }

    public required IConnectionMultiplexer Redis { get; set; }

    public override void Configure()
    {
        Put("admin/articles/{id:guid}/review");
        Version(1);
        SerializerContext(ArticlesSerializationContext.Default);
        AllowAnonymous(); // TODO: restrict to admin users once IAM admin accounts exist
        Description(b => b
            .WithTags(ApiTagConstants.Administration)
            .Accepts<SetArticleReviewDecisionDto>(MediaTypeNames.Application.Json)
            .Produces<ApiResponseForOpenApi<ArticleAdminDto>>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .Produces<ApiResponse>((int)HttpStatusCode.NotFound, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(SetArticleReviewDecisionDto req, CancellationToken ct)
    {
        var id = Route<Guid>("id");
        var article = await DocumentSession.LoadAsync<ArticleEntity>(id, ct);

        if (article is default(ArticleEntity))
        {
            await Send.ResponseAsync(
                ErrorResponseUtilities.ApiResponseWithErrors(
                    [$"Article with ID '{id}' was not found."],
                    (int)HttpStatusCode.NotFound),
                (int)HttpStatusCode.NotFound,
                ct);
            return;
        }

        if (!req.Approve && string.IsNullOrWhiteSpace(req.Comment))
        {
            await Send.ResponseAsync(
                ErrorResponseUtilities.ApiResponseWithErrors(
                    ["A comment is required when rejecting an article."],
                    (int)HttpStatusCode.BadRequest),
                (int)HttpStatusCode.BadRequest,
                ct);
            return;
        }

        // ArticleEntity is an init-only record — update by storing a `with` copy (same Id = upsert).
        var updated = req.Approve
            ? article with
            {
                ReviewStatus = ArticleReviewStatus.Approved,
                ReviewComment = string.IsNullOrWhiteSpace(req.Comment) ? null : req.Comment.Trim(),
                PublishedAt = article.PublishedAt ?? DateTimeOffset.UtcNow
            }
            : article with
            {
                ReviewStatus = ArticleReviewStatus.Rejected,
                ReviewComment = req.Comment!.Trim(),
                PublishedAt = null
            };

        DocumentSession.Store(updated);
        await DocumentSession.SaveChangesAsync(ct);

        // Approval/rejection flips public visibility — evict the public caches.
        try
        {
            var db = Redis.GetDatabase();
            await db.KeyDeleteAsync(ArticlesCacheKeys.Latest);
            await db.KeyDeleteAsync(ArticlesCacheKeys.SlugPrefix + updated.Slug);
        }
        catch
        {
            // Eviction is best-effort; a stale entry expires via TTL anyway.
        }

        var result = Maybe.Create(ArticleStatusMapper.ToAdminDto(updated));

        await Send.ResponseAsync(
            result.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result.ToStatusCode(),
            ct);
    }
}
