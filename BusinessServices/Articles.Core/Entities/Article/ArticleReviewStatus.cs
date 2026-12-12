namespace snowcoreBlog.Backend.Articles.Core.Entities.Article;

/// <summary>
/// Review workflow state of an article (author submission → admin decision).
/// Mirrored for transport as <c>ArticleReviewStatusDto</c> in PublicApi.
/// </summary>
public enum ArticleReviewStatus
{
    /// <summary>
    /// Created by the author, not yet submitted for review.
    /// </summary>
    Draft = 0,

    /// <summary>
    /// Submitted by the author; waiting for an admin decision.
    /// </summary>
    PendingReview = 1,

    /// <summary>
    /// Approved by an admin (published immediately on approval).
    /// </summary>
    Approved = 2,

    /// <summary>
    /// Rejected by an admin; the author may revise and resubmit.
    /// </summary>
    Rejected = 3
}
