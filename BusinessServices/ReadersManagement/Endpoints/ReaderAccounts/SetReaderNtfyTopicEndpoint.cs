using System.Net;
using System.Net.Mime;
using FastEndpoints;
using MaybeResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using snowcoreBlog.Backend.ReadersManagement.Constants;
using snowcoreBlog.Backend.ReadersManagement.ErrorResults;
using snowcoreBlog.Backend.ReadersManagement.Extensions;
using snowcoreBlog.Backend.ReadersManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.Backend.Shared.Core.Constants;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;
using snowcoreBlog.PublicApi.Validation.Dto;

namespace snowcoreBlog.Backend.ReadersManagement.Endpoints.ReaderAccounts;

public class SetReaderNtfyTopicEndpoint(IReaderRepository readerRepository) : Endpoint<SetReaderNtfyTopicDto, ApiResponse?>
{
    public IOptions<JsonOptions> JsonOptions { get; set; }

    public override void Configure()
    {
        Post("ntfy/topic");
        Version(1);
        SerializerContext(ReadersManagementSerializationContext.Default);
        Validator<SetReaderNtfyTopicValidator>();
        EnableAntiforgery();
        Claims(ReaderAccountClaimConstants.ReaderAccountReaderAccountClaimKey);
        Description(b => b
            .WithTags(ApiTagConstants.ReaderAccountManagement)
            .Accepts<SetReaderNtfyTopicDto>(MediaTypeNames.Application.Json)
            .Produces<ApiResponseForOpenApi<ReaderNtfyTopicDto>>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .Produces<ApiResponse>((int)HttpStatusCode.BadRequest, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(SetReaderNtfyTopicDto req, CancellationToken ct)
    {
        IMaybe<ReaderNtfyTopicDto> result;
        if (!User.TryGetReaderUserId(out var userId))
        {
            result = ReaderAccountCouldNotReadDataError<ReaderNtfyTopicDto>.Create(
                ReaderAccountUserConstants.RequestAuthDataUnableToGetData);
        }
        else
        {
            var reader = await readerRepository.GetByUserIdAsync(userId, ct);
            if (reader is default(Core.Entities.Reader.ReaderEntity))
            {
                result = ReaderAccountNotExistsError<ReaderNtfyTopicDto>.Create(
                    ReaderAccountUserConstants.ReaderAccountDoesNotExist);
            }
            else
            {
                try
                {
                    var updated = reader with { NtfyTopic = req.Topic.Trim() };
                    await readerRepository.AddOrUpdateAsync(updated, updated.Id, saveChange: true, token: ct);
                    result = Maybe.Create(new ReaderNtfyTopicDto { Topic = updated.NtfyTopic });
                }
                catch (Exception)
                {
                    result = ReaderNtfyTopicUpdateError<ReaderNtfyTopicDto>.Create(
                        ReaderAccountUserConstants.ReaderNtfyTopicUnableToSave);
                }
            }
        }

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }
}