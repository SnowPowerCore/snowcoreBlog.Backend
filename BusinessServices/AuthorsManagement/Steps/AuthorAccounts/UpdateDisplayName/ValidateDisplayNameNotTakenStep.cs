using MaybeResults;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.AuthorsManagement.Context;
using snowcoreBlog.Backend.AuthorsManagement.Delegates;
using snowcoreBlog.Backend.AuthorsManagement.ErrorResults;
using snowcoreBlog.Backend.AuthorsManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.AuthorsManagement.Steps.AuthorAccounts.UpdateDisplayName;

/// <summary>
/// Rejects display names already claimed by another author — the same
/// authority the become-author flow uses, so a name claimed between page load
/// and submit is still rejected here.
/// </summary>
public class ValidateDisplayNameNotTakenStep(IAuthorRepository authorRepository) : IStep<UpdateAuthorDisplayNameDelegate, UpdateAuthorDisplayNameContext, IMaybe<AuthorProfileDto>>
{
    public async Task<IMaybe<AuthorProfileDto>> InvokeAsync(UpdateAuthorDisplayNameContext context, UpdateAuthorDisplayNameDelegate next, CancellationToken token = default)
    {
        if (!context.DisplayNameChanged)
        {
            return await next(context, token);
        }

        var displayNameTaken = await authorRepository.AnyByDisplayNameAsync(context.EffectiveDisplayName, token);
        if (displayNameTaken)
        {
            return AuthorDisplayNameNotAvailableError<AuthorProfileDto>.Create(
                "Display name is already taken");
        }

        return await next(context, token);
    }
}
