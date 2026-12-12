using MaybeResults;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.Articles.Constants;
using snowcoreBlog.Backend.Articles.Context;
using snowcoreBlog.Backend.Articles.Core.Entities.Article;
using snowcoreBlog.Backend.Articles.Delegates;
using snowcoreBlog.Backend.Articles.ErrorResults;
using snowcoreBlog.Backend.Articles.Interfaces.Repositories.Marten;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using StackExchange.Redis;

namespace snowcoreBlog.Backend.Articles.Steps.Articles.SubmitForReview;

public class SubmitArticleForReviewStep(IArticleRepository repository, IConnectionMultiplexer redis)
    : IStep<SubmitArticleForReviewDelegate, SubmitArticleForReviewContext, IMaybe<ArticleAdminDto>>
{
    public async Task<IMaybe<ArticleAdminDto>> InvokeAsync(SubmitArticleForReviewContext context, SubmitArticleForReviewDelegate next, CancellationToken token = default)
    {
        var article = context.LoadedArticle;
        if (article is default(ArticleEntity))
        {
            return ArticleSubmissionError<ArticleAdminDto>.Create("The article was not loaded for submission.");
        }

        var submitted = article with
        {
            ReviewStatus = ArticleReviewStatus.PendingReview,
            SubmittedForReviewAt = DateTimeOffset.UtcNow
        };
        await repository.UpdateAsync(submitted, token);

        // Evict the public caches; the article is still unpublished but the next
        // approval flips visibility and the stale entries must not outlive it.
        try
        {
            var db = redis.GetDatabase();
            await db.KeyDeleteAsync(ArticlesCacheKeys.Latest);
            await db.KeyDeleteAsync(ArticlesCacheKeys.SlugPrefix + submitted.Slug);
        }
        catch
        {
            // Eviction is best-effort; a stale entry expires via TTL anyway.
        }

        context.LoadedArticle = submitted;
        return await next(context, token);
    }
}
