using MassTransit;
using MaybeResults;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.IAM.Core.Contracts;
using snowcoreBlog.Backend.ReadersManagement.Constants;
using snowcoreBlog.Backend.ReadersManagement.Context;
using snowcoreBlog.Backend.ReadersManagement.Delegates;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Utilities.DataResult;

namespace snowcoreBlog.Backend.ReadersManagement.Steps.ReaderAccount.Profile;

/// <summary>
/// Re-validates nickname uniqueness against IAM whenever the update actually
/// changes the nickname — the same authority the registration flow uses, so a
/// nickname claimed by another account between page load and submit is still
/// rejected here.
/// </summary>
public class ValidateUpdatedNickNameNotTakenStep(IRequestClient<ValidateUserNickNameTaken> requestClient) : IStep<UpdateReaderProfileDelegate, UpdateReaderProfileContext, IMaybe<ReaderProfileDto>>
{
    public async Task<IMaybe<ReaderProfileDto>> InvokeAsync(UpdateReaderProfileContext context, UpdateReaderProfileDelegate next, CancellationToken token = default)
    {
        if (!context.NickNameChanged)
        {
            return await next(context, token);
        }

        var result = await requestClient.GetResponse<DataResult<UserNickNameTakenValidationResult>>(
            new ValidateUserNickNameTaken() { NickName = context.EffectiveNickName }, token);
        if (!result.Message.IsSuccess)
        {
            return NickNameError<ReaderProfileDto>.Create(
                UserNickNameConstants.Failed, result.Message.Errors);
        }

        if (result.Message.Value!.WasTaken)
        {
            return NickNameError<ReaderProfileDto>.Create(
                UserNickNameConstants.NickNameAlreadyExists);
        }

        return await next(context, token);
    }
}
