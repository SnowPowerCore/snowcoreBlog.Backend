using MassTransit;
using MaybeResults;
using Microsoft.Extensions.Logging;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.Articles.Constants;
using snowcoreBlog.Backend.Articles.Context;
using snowcoreBlog.Backend.Articles.Core.Entities.Article;
using snowcoreBlog.Backend.Articles.Delegates;
using snowcoreBlog.Backend.Articles.ErrorResults;
using snowcoreBlog.Backend.Articles.Steps.Articles.Shared;
using snowcoreBlog.Backend.Push.Core.Contracts;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Utilities.DataResult;

namespace snowcoreBlog.Backend.Articles.Steps.Articles.SubmitForReview;

public class NotifyAdminsOfSubmissionStep(IRequestClient<SendGenericPush> pushClient, ILogger<NotifyAdminsOfSubmissionStep> logger)
    : IStep<SubmitArticleForReviewDelegate, SubmitArticleForReviewContext, IMaybe<ArticleAdminDto>>
{
    private static readonly TimeSpan PushTimeout = TimeSpan.FromSeconds(5);

    public async Task<IMaybe<ArticleAdminDto>> InvokeAsync(SubmitArticleForReviewContext context, SubmitArticleForReviewDelegate next, CancellationToken token = default)
    {
        var article = context.LoadedArticle;
        if (article is default(ArticleEntity))
        {
            return ArticleSubmissionError<ArticleAdminDto>.Create("The article was not loaded for submission.");
        }

        // Best-effort admin notification: an unavailable push backend must not
        // fail an already-persisted submission.
        try
        {
            var push = new SendGenericPush
            {
                Topic = ArticlesReviewConstants.AdminReviewPushTopic,
                Subject = "New article submitted for review",
                Content = $"\"{article.Title}\" is waiting for a review decision.",
                ClickUri = "/admin/articles",
                Tags = ["memo"]
            };

            using var pushTimeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            pushTimeout.CancelAfter(PushTimeout);
            await pushClient.GetResponse<DataResult<GenericPushSent>>(push, pushTimeout.Token);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("Admin review push for article {ArticleId} timed out.", article.Id);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Admin review push for article {ArticleId} could not be delivered.", article.Id);
        }

        return Maybe.Create(ArticleStatusMapper.ToAdminDto(article));
    }
}
