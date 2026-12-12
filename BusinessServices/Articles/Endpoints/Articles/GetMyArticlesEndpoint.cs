using System.Net;
using System.Net.Mime;
using FastEndpoints;
using Marten;
using MaybeResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using snowcoreBlog.Backend.Articles.Interfaces.Repositories.Marten;
using snowcoreBlog.Backend.Articles.Steps.Articles.Shared;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;

namespace snowcoreBlog.Backend.Articles.Endpoints.Articles;

/// <summary>
/// Author: lists the caller's own articles (any review state) with the admin
/// decision data — single repository query, no pipeline.
/// </summary>
public class GetMyArticlesEndpoint : EndpointWithoutRequest<ApiResponse?>
{
    public required IOptions<JsonOptions> JsonOptions { get; set; }

    public required IArticleRepository ArticleRepository { get; set; }

    public override void Configure()
    {
        Get("mine");
        Version(1);
        SerializerContext(ArticlesSerializationContext.Default);
        EnableAntiforgery();
        Claims("authorAccount");
        Description(b => b
            .WithTags(ApiTagConstants.Articles)
            .Produces<ApiResponseForOpenApi<List<ArticleAdminDto>>>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = User?.FindFirst("sub")?.Value;
        var authorUserId = Guid.TryParse(userId, out var u) ? u : Guid.Empty;

        var articles = await ArticleRepository.GetByAuthorAsync(authorUserId, ct);
        var result = Maybe.Create(articles
            .Select(static article => ArticleStatusMapper.ToAdminDto(article))
            .ToList());

        await Send.ResponseAsync(
            result.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result.ToStatusCode(),
            ct);
    }
}
