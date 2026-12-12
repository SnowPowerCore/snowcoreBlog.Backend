using MinimalStepifiedSystem.Base;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.AuthorsManagement.Context;

public class UpdateAuthorDisplayNameContext(Guid authorId, UpdateAuthorDisplayNameDto request, bool skipDisplayNameCooldown) : BaseGenericContext
{
    public Guid AuthorId { get; } = authorId;

    public UpdateAuthorDisplayNameDto Request { get; } = request;

    /// <summary>Admin-initiated edits bypass the once-per-month display-name cooldown.</summary>
    public bool SkipDisplayNameCooldown { get; } = skipDisplayNameCooldown;

    /// <summary>Loaded by <c>ResolveAuthorForDisplayNameUpdateStep</c>.</summary>
    public Core.Entities.Author.AuthorEntity? Author { get; set; }

    /// <summary>Whether the request actually changes the display name (drives cooldown + uniqueness checks).</summary>
    public bool DisplayNameChanged { get; set; }

    /// <summary>Trimmed display name the entity should carry after the update.</summary>
    public string EffectiveDisplayName { get; set; } = string.Empty;
}
