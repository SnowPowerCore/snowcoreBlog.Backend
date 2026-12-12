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
using snowcoreBlog.Backend.ReadersManagement.Services;
using snowcoreBlog.Backend.Shared.Core.Constants;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;

namespace snowcoreBlog.Backend.ReadersManagement.Endpoints.ReaderAccounts;

public class SendReaderTestPushEndpoint(IReaderRepository readerRepository,
                                        ReaderPushPublisher pushPublisher) : Endpoint<SendReaderTestPushDto, ApiResponse?>
{
    public IOptions<JsonOptions> JsonOptions { get; set; }

    public override void Configure()
    {
        Post("ntfy/test-push");
        Version(1);
        SerializerContext(ReadersManagementSerializationContext.Default);
        EnableAntiforgery();
        Claims(ReaderAccountClaimConstants.ReaderAccountReaderAccountClaimKey);
        Description(b => b
            .WithTags(ApiTagConstants.ReaderAccountManagement)
            .Accepts<SendReaderTestPushDto>(MediaTypeNames.Application.Json)
            .Produces<ApiResponseForOpenApi<ReaderNtfyTopicDto>>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .Produces<ApiResponse>((int)HttpStatusCode.BadRequest, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(SendReaderTestPushDto req, CancellationToken ct)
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
                // Explicit topic override wins; fall back to the reader's stored topic.
                var topic = req.Topic.IsNtfyTopicValid()
                    ? req.Topic.Trim()
                    : reader.NtfyTopic;
                if (!topic.IsNtfyTopicValid())
                {
                    result = ReaderNtfyTopicNotConfiguredError<ReaderNtfyTopicDto>.Create(
                        ReaderAccountUserConstants.ReaderNtfyTopicNotConfigured);
                }
                else
                {
                    try
                    {
                        var subject = string.IsNullOrWhiteSpace(req.Subject)
                            ? "snowcoreBlog test push"
                            : req.Subject.Trim();
                        var content = string.IsNullOrWhiteSpace(req.Content)
                            ? "If you can read this, ntfy push works end-to-end."
                            : req.Content.Trim();
                        await pushPublisher.SendTestPushAsync(topic, subject, content, ct);
                        result = Maybe.Create(new ReaderNtfyTopicDto { Topic = topic });
                    }
                    catch (Exception)
                    {
                        result = ReaderTestPushSendError<ReaderNtfyTopicDto>.Create(
                            ReaderAccountUserConstants.ReaderTestPushUnableToSend);
                    }
                }
            }
        }

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }
}