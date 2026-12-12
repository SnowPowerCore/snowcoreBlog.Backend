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

/// <summary>
/// Reader: returns the profile of the account carrying the reader JWT.
/// </summary>
public class GetReaderProfileEndpoint(IReaderRepository readerRepository) : EndpointWithoutRequest<ApiResponse?>
{
    public IOptions<JsonOptions> JsonOptions { get; set; }

    public override void Configure()
    {
        Get("profile");
        Version(1);
        SerializerContext(ReadersManagementSerializationContext.Default);
        EnableAntiforgery();
        Claims(ReaderAccountClaimConstants.ReaderAccountReaderAccountClaimKey);
        Description(b => b
            .WithTags(ApiTagConstants.ReaderAccountManagement)
            .Produces<ApiResponseForOpenApi<ReaderProfileDto>>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .Produces<ApiResponse>((int)HttpStatusCode.BadRequest, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        IMaybe<ReaderProfileDto> result;
        if (!User.TryGetReaderUserId(out var userId))
        {
            result = ReaderAccountCouldNotReadDataError<ReaderProfileDto>.Create(
                ReaderAccountUserConstants.RequestAuthDataUnableToGetData);
        }
        else
        {
            var reader = await readerRepository.GetByUserIdAsync(userId, ct);
            result = reader is not default(Core.Entities.Reader.ReaderEntity)
                ? Maybe.Create(reader.ToProfileDto())
                : ReaderAccountNotExistsError<ReaderProfileDto>.Create(
                    ReaderAccountUserConstants.ReaderAccountDoesNotExist);
        }

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }
}
