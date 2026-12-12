using MaybeResults;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.AuthorsManagement.Context;
using snowcoreBlog.Backend.AuthorsManagement.Delegates;
using snowcoreBlog.Backend.AuthorsManagement.ErrorResults;
using snowcoreBlog.Backend.AuthorsManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.AuthorsManagement.Steps.AuthorAccounts.UpdateDisplayName;

/// <summary>
/// Loads the author entity the display-name update targets. Both the
/// self-service (author id resolved from the reader JWT via the shared user id)
/// and the admin (author id from the route) callers funnel through this step.
/// </summary>
public class ResolveAuthorForDisplayNameUpdateStep(IAuthorRepository authorRepository) : IStep<UpdateAuthorDisplayNameDelegate, UpdateAuthorDisplayNameContext, IMaybe<AuthorProfileDto>>
{
    public async Task<IMaybe<AuthorProfileDto>> InvokeAsync(UpdateAuthorDisplayNameContext context, UpdateAuthorDisplayNameDelegate next, CancellationToken token = default)
    {
        var author = await authorRepository.GetByIdAsync(context.AuthorId, token);
        if (author is default(Core.Entities.Author.AuthorEntity))
        {
            return AuthorAccountNotExistsError<AuthorProfileDto>.Create(
                "Author account does not exist");
        }

        context.Author = author;
        return await next(context, token);
    }
}
