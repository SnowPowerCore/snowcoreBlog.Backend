using snowcoreBlog.Backend.Shared.Core.Base;

namespace snowcoreBlog.Backend.AuthorsManagement.Core.Entities.Author;

public record AuthorEntity : BaseEntity
{
    public required Guid UserId { get; init; }
    
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>UTC timestamp of the last display-name change; null while it was never changed.</summary>
    public DateTime? DisplayNameChangedAtUtc { get; init; }
}