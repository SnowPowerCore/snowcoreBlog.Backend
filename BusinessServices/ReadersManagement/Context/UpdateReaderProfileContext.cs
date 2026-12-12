using MinimalStepifiedSystem.Base;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.ReadersManagement.Context;

public class UpdateReaderProfileContext(Guid readerId, UpdateReaderProfileDto request, bool skipNickNameCooldown) : BaseGenericContext
{
    public Guid ReaderId { get; } = readerId;

    public UpdateReaderProfileDto Request { get; } = request;

    /// <summary>Admin-initiated edits bypass the once-per-month nickname cooldown.</summary>
    public bool SkipNickNameCooldown { get; } = skipNickNameCooldown;

    /// <summary>Loaded by <c>ResolveReaderForProfileUpdateStep</c>.</summary>
    public Core.Entities.Reader.ReaderEntity? Reader { get; set; }

    /// <summary>Whether the request actually changes the nickname (drives cooldown + uniqueness checks).</summary>
    public bool NickNameChanged { get; set; }

    /// <summary>Trimmed nickname the entity should carry after the update.</summary>
    public string EffectiveNickName { get; set; } = string.Empty;
}
