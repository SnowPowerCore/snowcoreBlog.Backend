using MaybeResults;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.Articles.Context;
using snowcoreBlog.Backend.Articles.Core.Entities.Article;
using snowcoreBlog.Backend.Articles.Delegates;
using snowcoreBlog.Backend.Articles.ErrorResults;
using snowcoreBlog.Backend.Articles.Interfaces.Repositories.Marten;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.Articles.Steps.Articles.SubmitForReview;

public class ValidateArticleOwnershipStep(IArticleRepository repository)
    : IStep<SubmitArticleForReviewDelegate, SubmitArticleForReviewContext, IMaybe<ArticleAdminDto>>
{
    public async Task<IMaybe<ArticleAdminDto>> InvokeAsync(SubmitArticleForReviewContext context, SubmitArticleForReviewDelegate next, CancellationToken token = default)
    {
        var article = await repository.GetByIdAsync(context.ArticleId, token);
        if (article is default(ArticleEntity))
        {
            return ArticleNotFoundError<ArticleAdminDto>.Create($"Article with ID '{context.ArticleId}' was not found.");
        }

        if (!article.AuthorUserIds.Contains(context.AuthorUserId))
        {
            return ArticleSubmissionError<ArticleAdminDto>.Create("Only one of the article's authors can submit it for review.");
        }

        context.LoadedArticle = article;
        return await next(context, token);
    }
}
