using snowcoreBlog.Backend.Articles.Core.Entities.Article;

namespace snowcoreBlog.Backend.Articles.Context;

public class SubmitArticleForReviewContext(Guid articleId, Guid authorUserId)
{
    public Guid ArticleId { get; } = articleId;

    public Guid AuthorUserId { get; } = authorUserId;

    // Set by ValidateArticleOwnershipStep; carried through the rest of the pipeline.
    public ArticleEntity? LoadedArticle { get; set; }
}
