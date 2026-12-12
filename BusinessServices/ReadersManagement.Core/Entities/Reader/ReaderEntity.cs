using snowcoreBlog.Backend.Shared.Core.Base;

namespace snowcoreBlog.Backend.ReadersManagement.Core.Entities.Reader;

public record ReaderEntity : BaseEntity
{
    public required Guid UserId { get; init; }

    public string NickName { get; init; } = string.Empty;

    /// <summary>
    /// ntfy topic this reader subscribes to on their device; empty until the
    /// reader registers one. Push notifications are addressed by this topic.
    /// </summary>
    public string NtfyTopic { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public string Bio { get; init; } = string.Empty;

    public string PhoneNumber { get; init; } = string.Empty;

    /// <summary>Documents-service document id of the avatar; Guid.Empty when unset.</summary>
    public Guid AvatarDocumentId { get; init; }

    /// <summary>UTC timestamp of the last nickname change; null while the nickname was never changed.</summary>
    public DateTime? NickNameChangedAtUtc { get; init; }
}