using snowcoreBlog.Backend.Articles.Core.Entities.Article;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.Articles.Steps.Articles.Shared;

/// <summary>
/// Single mapping point between the entity-side review status and the
/// PublicApi DTO, plus the shared ArticleEntity → ArticleAdminDto projection.
/// </summary>
public static class ArticleStatusMapper
{
    public static ArticleReviewStatusDto ToDto(ArticleReviewStatus status) => status switch
    {
        ArticleReviewStatus.Draft => ArticleReviewStatusDto.Draft,
        ArticleReviewStatus.PendingReview => ArticleReviewStatusDto.PendingReview,
        ArticleReviewStatus.Approved => ArticleReviewStatusDto.Approved,
        ArticleReviewStatus.Rejected => ArticleReviewStatusDto.Rejected,
        _ => ArticleReviewStatusDto.Draft
    };

    public static ArticleReviewStatus ToEntity(ArticleReviewStatusDto status) => status switch
    {
        ArticleReviewStatusDto.Draft => ArticleReviewStatus.Draft,
        ArticleReviewStatusDto.PendingReview => ArticleReviewStatus.PendingReview,
        ArticleReviewStatusDto.Approved => ArticleReviewStatus.Approved,
        ArticleReviewStatusDto.Rejected => ArticleReviewStatus.Rejected,
        _ => ArticleReviewStatus.Draft
    };

    public static ArticleAdminDto ToAdminDto(ArticleEntity article) => new()
    {
        Id = article.Id,
        Title = article.Title,
        Slug = article.Slug,
        Tags = article.Tags,
        Category = article.Category,
        CoverImageUrl = article.CoverImageUrl,
        LatestSnapshotId = article.LatestSnapshotId,
        PublishedAt = article.PublishedAt,
        ReviewStatus = ToDto(article.ReviewStatus),
        ReviewComment = article.ReviewComment,
        SubmittedForReviewAt = article.SubmittedForReviewAt,
    };
}
