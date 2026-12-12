using MaybeResults;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.Articles.Context;
using snowcoreBlog.Backend.Articles.Core.Entities.Article;
using snowcoreBlog.Backend.Articles.Delegates;
using snowcoreBlog.Backend.Articles.ErrorResults;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.Articles.Steps.Articles.SubmitForReview;

public class ValidateArticleSubmissionStateStep
    : IStep<SubmitArticleForReviewDelegate, SubmitArticleForReviewContext, IMaybe<ArticleAdminDto>>
{
    public Task<IMaybe<ArticleAdminDto>> InvokeAsync(SubmitArticleForReviewContext context, SubmitArticleForReviewDelegate next, CancellationToken token = default)
    {
        var article = context.LoadedArticle;
        if (article is default(ArticleEntity))
        {
            return Task.FromResult<IMaybe<ArticleAdminDto>>(
                ArticleSubmissionError<ArticleAdminDto>.Create("The article was not loaded for submission."));
        }

        if (article.ReviewStatus is ArticleReviewStatus.PendingReview)
        {
            return Task.FromResult<IMaybe<ArticleAdminDto>>(
                ArticleSubmissionError<ArticleAdminDto>.Create("The article is already awaiting an admin review decision."));
        }

        if (article.ReviewStatus is ArticleReviewStatus.Approved && article.PublishedAt is not null)
        {
            return Task.FromResult<IMaybe<ArticleAdminDto>>(
                ArticleSubmissionError<ArticleAdminDto>.Create("The article is already approved and published."));
        }

        return next(context, token);
    }
}
