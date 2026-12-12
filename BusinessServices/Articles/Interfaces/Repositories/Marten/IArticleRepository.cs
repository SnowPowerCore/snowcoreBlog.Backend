using snowcoreBlog.Backend.Articles.Core.Entities.Article;

namespace snowcoreBlog.Backend.Articles.Interfaces.Repositories.Marten;

public interface IArticleRepository
{
    Task<bool> SlugExistsAsync(string slug, CancellationToken ct = default);
    Task<Guid> InsertArticleWithSnapshotAsync(ArticleEntity entity, ArticleSnapshotEntity snapshot, CancellationToken ct = default);
    Task InsertSnapshotAsync(ArticleSnapshotEntity snapshot, CancellationToken ct = default);
    Task<ArticleSnapshotEntity?> GetLatestSnapshotAsync(Guid articleId, CancellationToken ct = default);
    // Public listing: published articles only (drafts/submissions stay gated until approved).
    Task<List<(ArticleEntity Article, ArticleSnapshotEntity? Snapshot)>> GetLatestArticlesWithSnapshotsAsync(int count, CancellationToken ct = default);
    // Public read: published articles only (drafts/submissions stay gated until approved).
    Task<(ArticleEntity Article, ArticleSnapshotEntity? Snapshot)?> GetBySlugWithLatestSnapshotAsync(string slug, CancellationToken ct = default);
    Task<ArticleEntity?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<ArticleEntity>> GetByAuthorAsync(Guid authorUserId, CancellationToken ct = default);
    Task UpdateAsync(ArticleEntity entity, CancellationToken ct = default);
}
