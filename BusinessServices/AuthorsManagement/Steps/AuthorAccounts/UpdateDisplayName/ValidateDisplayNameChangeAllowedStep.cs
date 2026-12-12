using MaybeResults;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.AuthorsManagement.Context;
using snowcoreBlog.Backend.AuthorsManagement.Delegates;
using snowcoreBlog.Backend.AuthorsManagement.ErrorResults;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;

namespace snowcoreBlog.Backend.AuthorsManagement.Steps.AuthorAccounts.UpdateDisplayName;

/// <summary>
/// Enforces the once-per-month display-name change rule: a rolling
/// <see cref="ProfileEditConstants.NickNameCooldownDays"/> window must have
/// passed since the last change. No-ops when the name is untouched and when
/// the caller is the admin surface (<c>SkipDisplayNameCooldown</c>).
/// </summary>
public class ValidateDisplayNameChangeAllowedStep : IStep<UpdateAuthorDisplayNameDelegate, UpdateAuthorDisplayNameContext, IMaybe<AuthorProfileDto>>
{
    public Task<IMaybe<AuthorProfileDto>> InvokeAsync(UpdateAuthorDisplayNameContext context, UpdateAuthorDisplayNameDelegate next, CancellationToken token = default)
    {
        var author = context.Author!;
        var requestedDisplayName = context.Request.DisplayName.Trim();

        context.DisplayNameChanged = !string.Equals(author.DisplayName, requestedDisplayName, StringComparison.Ordinal);
        context.EffectiveDisplayName = requestedDisplayName;

        if (!context.DisplayNameChanged || context.SkipDisplayNameCooldown)
        {
            return next(context, token);
        }

        if (author.DisplayNameChangedAtUtc is { } lastChangedAtUtc)
        {
            var elapsedDays = (DateTime.UtcNow - lastChangedAtUtc).TotalDays;
            if (elapsedDays < ProfileEditConstants.NickNameCooldownDays)
            {
                var nextAllowedAtUtc = lastChangedAtUtc.AddDays(ProfileEditConstants.NickNameCooldownDays);
                return Task.FromResult(AuthorDisplayNameChangeRestrictedError<AuthorProfileDto>.Create(
                    $"The display name can be changed only once every {ProfileEditConstants.NickNameCooldownDays} days. " +
                    $"The next change is possible after {nextAllowedAtUtc:yyyy-MM-dd} (UTC)."));
            }
        }

        return next(context, token);
    }
}
