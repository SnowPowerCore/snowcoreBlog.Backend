using MaybeResults;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.ReadersManagement.Context;
using snowcoreBlog.Backend.ReadersManagement.Delegates;
using snowcoreBlog.Backend.ReadersManagement.ErrorResults;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;

namespace snowcoreBlog.Backend.ReadersManagement.Steps.ReaderAccount.Profile;

/// <summary>
/// Enforces the once-per-month nickname change rule: a rolling
/// <see cref="ProfileEditConstants.NickNameCooldownDays"/> window must have
/// passed since the last change. No-ops when the nickname is untouched and
/// when the caller is the admin surface (<c>SkipNickNameCooldown</c>).
/// </summary>
public class ValidateNickNameChangeAllowedStep : IStep<UpdateReaderProfileDelegate, UpdateReaderProfileContext, IMaybe<ReaderProfileDto>>
{
    public Task<IMaybe<ReaderProfileDto>> InvokeAsync(UpdateReaderProfileContext context, UpdateReaderProfileDelegate next, CancellationToken token = default)
    {
        var reader = context.Reader!;
        var requestedNickName = context.Request.NickName.Trim();

        context.NickNameChanged = !string.Equals(reader.NickName, requestedNickName, StringComparison.Ordinal);
        context.EffectiveNickName = requestedNickName;

        if (!context.NickNameChanged || context.SkipNickNameCooldown)
        {
            return next(context, token);
        }

        if (reader.NickNameChangedAtUtc is { } lastChangedAtUtc)
        {
            var elapsedDays = (DateTime.UtcNow - lastChangedAtUtc).TotalDays;
            if (elapsedDays < ProfileEditConstants.NickNameCooldownDays)
            {
                var nextAllowedAtUtc = lastChangedAtUtc.AddDays(ProfileEditConstants.NickNameCooldownDays);
                return Task.FromResult(ReaderNickNameChangeRestrictedError<ReaderProfileDto>.Create(
                    $"The nickname can be changed only once every {ProfileEditConstants.NickNameCooldownDays} days. " +
                    $"The next change is possible after {nextAllowedAtUtc:yyyy-MM-dd} (UTC)."));
            }
        }

        return next(context, token);
    }
}
