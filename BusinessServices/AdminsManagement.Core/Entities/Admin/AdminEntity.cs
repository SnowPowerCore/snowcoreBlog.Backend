using snowcoreBlog.Backend.Shared.Core.Base;

namespace snowcoreBlog.Backend.AdminsManagement.Core.Entities.Admin;

/// <summary>
/// An administrator account. Every admin except the very first one MUST
/// reference the admin who invited them (<see cref="InvitedByAdminId"/>) вЂ”
/// enforced on the database level by a Postgres FK (nullable column, the
/// null is reserved for the bootstrap admin only).
/// </summary>
public record AdminEntity : BaseEntity
{
    public required string Email { get; init; }

    public string NickName { get; init; } = string.Empty;

    /// <summary>The admin who invited this admin. NULL only for the bootstrap admin.</summary>
    public Guid? InvitedByAdminId { get; init; }

    /// <summary>IAM identity (ApplicationAdminEntity.Id) created through the IAM CreateAdmin request.</summary>
    public required Guid IamUserId { get; init; }

    public DateTime InvitedAtUtc { get; init; } = DateTime.UtcNow;

    public bool IsActive { get; init; } = true;

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public string Bio { get; init; } = string.Empty;

    public string PhoneNumber { get; init; } = string.Empty;

    /// <summary>Documents-service document id of the avatar; Guid.Empty when unset.</summary>
    public Guid AvatarDocumentId { get; init; }

    /// <summary>UTC timestamp of the last nickname change; null while the nickname was never changed.</summary>
    public DateTime? NickNameChangedAtUtc { get; init; }
}
