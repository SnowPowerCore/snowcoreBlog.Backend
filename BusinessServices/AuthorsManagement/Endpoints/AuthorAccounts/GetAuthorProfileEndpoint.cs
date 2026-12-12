using System.Net;
using System.Net.Mime;
using System.Security.Claims;
using FastEndpoints;
using MaybeResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using snowcoreBlog.Backend.AuthorsManagement.ErrorResults;
using snowcoreBlog.Backend.AuthorsManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.Backend.Shared.Core.Constants;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;

namespace snowcoreBlog.Backend.AuthorsManagement.Endpoints.AuthorAccounts;

/// <summary>
/// Author: returns the author profile of the account carrying the reader JWT.
/// Authors share the reader identity — the author record hangs off the same user id.
/// </summary>
public class GetAuthorProfileEndpoint(IAuthorRepository authorRepository) : EndpointWithoutRequest<ApiResponse?>
{
    public IOptions<JsonOptions> JsonOptions { get; set; }

    public override void Configure()
    {
        Get("author/profile");
        Version(1);
        SerializerContext(AuthorsManagementSerializationContext.Default);
        EnableAntiforgery();
        Claims(ReaderAccountClaimConstants.ReaderAccountReaderAccountClaimKey);
        Description(b => b
            .WithTags(ApiTagConstants.AuthorManagement)
            .Produces<ApiResponseForOpenApi<AuthorProfileDto>>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .Produces<ApiResponse>((int)HttpStatusCode.BadRequest, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        IMaybe<AuthorProfileDto> result;
        var userIdRaw = User.FindFirstValue(ReaderAccountClaimConstants.ReaderAccountUserIdClaimKey);
        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            result = AuthorValidationError<AuthorProfileDto>.Create(
                "Unable to resolve the reader identity of the caller.");
        }
        else
        {
            var author = await authorRepository.GetByUserIdAsync(userId, ct);
            result = author is not default(Core.Entities.Author.AuthorEntity)
                ? Maybe.Create(new AuthorProfileDto
                {
                    Id = author.Id,
                    UserId = author.UserId,
                    DisplayName = author.DisplayName,
                    DisplayNameChangedAtUtc = author.DisplayNameChangedAtUtc
                })
                : AuthorAccountNotExistsError<AuthorProfileDto>.Create(
                    "Author account does not exist");
        }

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }
}
