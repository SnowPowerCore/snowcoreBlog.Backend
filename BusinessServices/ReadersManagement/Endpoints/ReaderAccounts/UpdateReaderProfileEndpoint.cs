using System.Net;
using System.Net.Mime;
using FastEndpoints;
using MaybeResults;
using Microsoft.AspNetCore.Http.Json;
using MinimalStepifiedSystem.Attributes;
using Microsoft.Extensions.Options;
using snowcoreBlog.Backend.ReadersManagement.Constants;
using snowcoreBlog.Backend.ReadersManagement.Context;
using snowcoreBlog.Backend.ReadersManagement.Delegates;
using snowcoreBlog.Backend.ReadersManagement.ErrorResults;
using snowcoreBlog.Backend.ReadersManagement.Extensions;
using snowcoreBlog.Backend.ReadersManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.Backend.ReadersManagement.Steps.ReaderAccount.Profile;
using snowcoreBlog.Backend.Shared.Core.Constants;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;
using snowcoreBlog.PublicApi.Validation.Dto;

namespace snowcoreBlog.Backend.ReadersManagement.Endpoints.ReaderAccounts;

/// <summary>
/// Reader: updates the own profile (nickname, names, bio, phone, avatar).
/// The nickname change is rate-limited to one per rolling month.
/// </summary>
public class UpdateReaderProfileEndpoint(IReaderRepository readerRepository) : Endpoint<UpdateReaderProfileDto, ApiResponse?>
{
    public IOptions<JsonOptions> JsonOptions { get; set; }

    [StepifiedProcess(Steps = [
        typeof(ResolveReaderForProfileUpdateStep),
        typeof(ValidateNickNameChangeAllowedStep),
        typeof(ValidateUpdatedNickNameNotTakenStep),
        typeof(UpdateReaderProfileStep),
    ])]
    protected UpdateReaderProfileDelegate UpdateReaderProfile { get; } = default!;

    public override void Configure()
    {
        Put("profile");
        Version(1);
        SerializerContext(ReadersManagementSerializationContext.Default);
        Validator<UpdateReaderProfileValidator>();
        EnableAntiforgery();
        Claims(ReaderAccountClaimConstants.ReaderAccountReaderAccountClaimKey);
        Description(b => b
            .WithTags(ApiTagConstants.ReaderAccountManagement)
            .Accepts<UpdateReaderProfileDto>(MediaTypeNames.Application.Json)
            .Produces<ApiResponseForOpenApi<ReaderProfileDto>>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .Produces<ApiResponse>((int)HttpStatusCode.BadRequest, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(UpdateReaderProfileDto req, CancellationToken ct)
    {
        IMaybe<ReaderProfileDto>? result;
        if (!User.TryGetReaderUserId(out var userId))
        {
            result = ReaderAccountCouldNotReadDataError<ReaderProfileDto>.Create(
                ReaderAccountUserConstants.RequestAuthDataUnableToGetData);
        }
        else
        {
            var reader = await readerRepository.GetByUserIdAsync(userId, ct);
            if (reader is default(Core.Entities.Reader.ReaderEntity))
            {
                result = ReaderAccountNotExistsError<ReaderProfileDto>.Create(
                    ReaderAccountUserConstants.ReaderAccountDoesNotExist);
            }
            else
            {
                var context = new UpdateReaderProfileContext(reader.Id, req, skipNickNameCooldown: false);
                result = await UpdateReaderProfile(context, ct);
            }
        }

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }
}
