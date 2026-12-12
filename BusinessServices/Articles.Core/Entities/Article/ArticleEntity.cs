using snowcoreBlog.Backend.Shared.Core.Base;

namespace snowcoreBlog.Backend.Articles.Core.Entities.Article;

public record ArticleEntity : BaseEntity
{
    // Support multiple authors; usually single author but allow many.
    public Guid[] AuthorUserIds { get; init; } = [];

    public required string Title { get; init; }

    public required string Slug { get; init; }

    // Latest snapshot id; this entity's Markdown is represented by the latest snapshot's content.
    public Guid LatestSnapshotId { get; init; }

    public DateTimeOffset? PublishedAt { get; init; }

    // Review workflow state (author submission → admin decision).
    public ArticleReviewStatus ReviewStatus { get; init; } = ArticleReviewStatus.Draft;

    // Admin decision note (rejection reason / approval note) shown to the author.
    public string? ReviewComment { get; init; }

    // When the author last submitted this article for review.
    public DateTimeOffset? SubmittedForReviewAt { get; init; }

    public string[] Tags { get; init; } = [];
    
    public string? CoverImageUrl { get; init; }

    // Free-form category (taxonomy-ish); null = uncategorized.
    public string? Category { get; init; }
}