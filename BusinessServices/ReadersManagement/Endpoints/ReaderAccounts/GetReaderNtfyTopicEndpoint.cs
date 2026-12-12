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

namespace snowcoreBlog.Backend.ReadersManagement.Endpoints.ReaderAccounts;

public class GetReaderNtfyTopicEndpoint(IReaderRepository readerRepository) : EndpointWithoutRequest<ApiResponse?>
{
    public IOptions<JsonOptions> JsonOptions { get; set; }

    public override void Configure()
    {
        Get("ntfy/topic");
        Version(1);
        SerializerContext(ReadersManagementSerializationContext.Default);
        EnableAntiforgery();
        Claims(ReaderAccountClaimConstants.ReaderAccountReaderAccountClaimKey);
        Description(b => b
            .WithTags(ApiTagConstants.ReaderAccountManagement)
            .Produces<ApiResponseForOpenApi<ReaderNtfyTopicDto>>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .Produces<ApiResponse>((int)HttpStatusCode.BadRequest, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(CancellationToken ct)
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
            result = reader is not default(Core.Entities.Reader.ReaderEntity)
                ? Maybe.Create(new ReaderNtfyTopicDto { Topic = reader.NtfyTopic })
                : ReaderAccountNotExistsError<ReaderNtfyTopicDto>.Create(
                    ReaderAccountUserConstants.ReaderAccountDoesNotExist);
        }

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }
}