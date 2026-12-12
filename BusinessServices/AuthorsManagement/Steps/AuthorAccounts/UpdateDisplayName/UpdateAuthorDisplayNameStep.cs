using MaybeResults;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.PublicApi.Services;
using snowcoreBlog.Backend.AuthorsManagement.Context;
using snowcoreBlog.Backend.AuthorsManagement.Delegates;
using snowcoreBlog.Backend.AuthorsManagement.ErrorResults;
using snowcoreBlog.Backend.AuthorsManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.AuthorsManagement.Steps.AuthorAccounts.UpdateDisplayName;

/// <summary>
/// Terminal step: persists the display-name change and refreshes the Fusion
/// availability state for BOTH names — the new one (now taken) and the old one
/// (now free again), so live availability watchers flip immediately.
/// The change timestamp moves only when the name actually changed, so
/// unrelated edits never consume the monthly window.
/// </summary>
public class UpdateAuthorDisplayNameStep(
    IAuthorRepository authorRepository,
    IAuthorDisplayNameAvailabilityService authorDisplayNameAvailabilityService) : IStep<UpdateAuthorDisplayNameDelegate, UpdateAuthorDisplayNameContext, IMaybe<AuthorProfileDto>>
{
    public async Task<IMaybe<AuthorProfileDto>> InvokeAsync(UpdateAuthorDisplayNameContext context, UpdateAuthorDisplayNameDelegate next, CancellationToken token = default)
    {
        var author = context.Author!;

        var updated = author with
        {
            DisplayName = context.EffectiveDisplayName,
            DisplayNameChangedAtUtc = context.DisplayNameChanged ? DateTime.UtcNow : author.DisplayNameChangedAtUtc
        };

        var saved = await authorRepository.AddOrUpdateAsync(updated, updated.Id, saveChange: true, token: token);
        if (saved is default(Core.Entities.Author.AuthorEntity))
        {
            return AuthorValidationError<AuthorProfileDto>.Create(
                "Author display name could not be saved");
        }

        if (context.DisplayNameChanged)
        {
            // Old name freed + new name claimed — both cached availability
            // states must invalidate for connected clients.
            await authorDisplayNameAvailabilityService.NotifyReservedAsync(author.DisplayName, token);
            await authorDisplayNameAvailabilityService.NotifyReservedAsync(saved.DisplayName, token);
        }

        return Maybe.Create(new AuthorProfileDto
        {
            Id = saved.Id,
            UserId = saved.UserId,
            DisplayName = saved.DisplayName,
            DisplayNameChangedAtUtc = saved.DisplayNameChangedAtUtc
        });
    }
}
