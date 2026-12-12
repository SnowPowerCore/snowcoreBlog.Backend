using MaybeResults;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.ReadersManagement.Constants;
using snowcoreBlog.Backend.ReadersManagement.Context;
using snowcoreBlog.Backend.ReadersManagement.Delegates;
using snowcoreBlog.Backend.ReadersManagement.ErrorResults;
using snowcoreBlog.Backend.ReadersManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.ReadersManagement.Steps.ReaderAccount.Profile;

/// <summary>
/// Loads the reader entity the profile update targets. Both the self-service
/// (reader id resolved from the JWT) and the admin (reader id from the route)
/// callers funnel through this step.
/// </summary>
public class ResolveReaderForProfileUpdateStep(IReaderRepository readerRepository) : IStep<UpdateReaderProfileDelegate, UpdateReaderProfileContext, IMaybe<ReaderProfileDto>>
{
    public async Task<IMaybe<ReaderProfileDto>> InvokeAsync(UpdateReaderProfileContext context, UpdateReaderProfileDelegate next, CancellationToken token = default)
    {
        var reader = await readerRepository.GetByIdAsync(context.ReaderId, token);
        if (reader is default(Core.Entities.Reader.ReaderEntity))
        {
            return ReaderAccountNotExistsError<ReaderProfileDto>.Create(
                ReaderAccountUserConstants.ReaderAccountDoesNotExist);
        }

        context.Reader = reader;
        return await next(context, token);
    }
}
