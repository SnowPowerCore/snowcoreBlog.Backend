namespace snowcoreBlog.Backend.Articles.Constants;

/// <summary>
/// Constants for the article review workflow (author submission → admin decision).
/// </summary>
public static class ArticlesReviewConstants
{
    /// <summary>ntfy topic admins subscribe to for new review submissions.</summary>
    public const string AdminReviewPushTopic = "snowcoreblog-article-review";
}
