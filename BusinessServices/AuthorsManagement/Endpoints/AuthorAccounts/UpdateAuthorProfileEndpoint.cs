using System.Net;
using System.Net.Mime;
using System.Security.Claims;
using FastEndpoints;
using MaybeResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using MinimalStepifiedSystem.Attributes;
using snowcoreBlog.Backend.AuthorsManagement.Context;
using snowcoreBlog.Backend.AuthorsManagement.Delegates;
using snowcoreBlog.Backend.AuthorsManagement.ErrorResults;
using snowcoreBlog.Backend.AuthorsManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.Backend.AuthorsManagement.Steps.AuthorAccounts.UpdateDisplayName;
using snowcoreBlog.Backend.Shared.Core.Constants;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;
using snowcoreBlog.PublicApi.Validation.Dto;

namespace snowcoreBlog.Backend.AuthorsManagement.Endpoints.AuthorAccounts;

/// <summary>
/// Author: updates the own display name. The change is rate-limited to one
/// per rolling month.
/// </summary>
public class UpdateAuthorProfileEndpoint(IAuthorRepository authorRepository) : Endpoint<UpdateAuthorDisplayNameDto, ApiResponse?>
{
    public IOptions<JsonOptions> JsonOptions { get; set; }

    [StepifiedProcess(Steps = [
        typeof(ResolveAuthorForDisplayNameUpdateStep),
        typeof(ValidateDisplayNameChangeAllowedStep),
        typeof(ValidateDisplayNameNotTakenStep),
        typeof(UpdateAuthorDisplayNameStep),
    ])]
    protected UpdateAuthorDisplayNameDelegate UpdateAuthorDisplayName { get; } = default!;

    public override void Configure()
    {
        Put("author/profile");
        Version(1);
        SerializerContext(AuthorsManagementSerializationContext.Default);
        Validator<UpdateAuthorDisplayNameValidator>();
        EnableAntiforgery();
        Claims(ReaderAccountClaimConstants.ReaderAccountReaderAccountClaimKey);
        Description(b => b
            .WithTags(ApiTagConstants.AuthorManagement)
            .Accepts<UpdateAuthorDisplayNameDto>(MediaTypeNames.Application.Json)
            .Produces<ApiResponseForOpenApi<AuthorProfileDto>>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .Produces<ApiResponse>((int)HttpStatusCode.BadRequest, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(UpdateAuthorDisplayNameDto req, CancellationToken ct)
    {
        IMaybe<AuthorProfileDto>? result;
        var userIdRaw = User.FindFirstValue(ReaderAccountClaimConstants.ReaderAccountUserIdClaimKey);
        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            result = AuthorValidationError<AuthorProfileDto>.Create(
                "Unable to resolve the reader identity of the caller.");
        }
        else
        {
            var author = await authorRepository.GetByUserIdAsync(userId, ct);
            if (author is default(Core.Entities.Author.AuthorEntity))
            {
                result = AuthorAccountNotExistsError<AuthorProfileDto>.Create(
                    "Author account does not exist");
            }
            else
            {
                var context = new UpdateAuthorDisplayNameContext(author.Id, req, skipDisplayNameCooldown: false);
                result = await UpdateAuthorDisplayName(context, ct);
            }
        }

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }
}
