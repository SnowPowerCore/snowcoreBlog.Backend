using MaybeResults;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.ReadersManagement.Constants;
using snowcoreBlog.Backend.ReadersManagement.Context;
using snowcoreBlog.Backend.ReadersManagement.Delegates;
using snowcoreBlog.Backend.ReadersManagement.ErrorResults;
using snowcoreBlog.Backend.ReadersManagement.Extensions;
using snowcoreBlog.Backend.ReadersManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.ReadersManagement.Steps.ReaderAccount.Profile;

/// <summary>
/// Terminal step: persists the profile update. The nickname change timestamp
/// moves only when the nickname actually changed, so unrelated profile edits
/// never consume the monthly window.
/// </summary>
public class UpdateReaderProfileStep(IReaderRepository readerRepository) : IStep<UpdateReaderProfileDelegate, UpdateReaderProfileContext, IMaybe<ReaderProfileDto>>
{
    public async Task<IMaybe<ReaderProfileDto>> InvokeAsync(UpdateReaderProfileContext context, UpdateReaderProfileDelegate next, CancellationToken token = default)
    {
        var reader = context.Reader!;
        var request = context.Request;

        var updated = reader with
        {
            NickName = context.EffectiveNickName,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Bio = request.Bio.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            AvatarDocumentId = request.AvatarDocumentId,
            NickNameChangedAtUtc = context.NickNameChanged ? DateTime.UtcNow : reader.NickNameChangedAtUtc
        };

        var saved = await readerRepository.AddOrUpdateAsync(updated, updated.Id, saveChange: true, token: token);
        if (saved is default(Core.Entities.Reader.ReaderEntity))
        {
            return ReaderProfileUnableToUpdateError<ReaderProfileDto>.Create(
                ReaderAccountUserConstants.ReaderProfileUnableToUpdate);
        }

        return Maybe.Create(saved.ToProfileDto());
    }
}
