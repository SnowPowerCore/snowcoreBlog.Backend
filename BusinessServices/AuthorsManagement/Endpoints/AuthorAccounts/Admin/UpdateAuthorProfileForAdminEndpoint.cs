using System.Net;
using System.Net.Mime;
using FastEndpoints;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using MinimalStepifiedSystem.Attributes;
using snowcoreBlog.Backend.AuthorsManagement.Context;
using snowcoreBlog.Backend.AuthorsManagement.Delegates;
using snowcoreBlog.Backend.AuthorsManagement.Steps.AuthorAccounts.UpdateDisplayName;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;
using snowcoreBlog.PublicApi.Validation.Dto;

namespace snowcoreBlog.Backend.AuthorsManagement.Endpoints.AuthorAccounts.Admin;

/// <summary>
/// Admin: updates the display name of an author account by author entity id.
/// Admin edits bypass the once-per-month cooldown the self-service surface enforces.
/// </summary>
public class UpdateAuthorProfileForAdminEndpoint : Endpoint<UpdateAuthorDisplayNameDto, ApiResponse?>
{
    public required IOptions<JsonOptions> JsonOptions { get; set; }

    [StepifiedProcess(Steps = [
        typeof(ResolveAuthorForDisplayNameUpdateStep),
        typeof(ValidateDisplayNameChangeAllowedStep),
        typeof(ValidateDisplayNameNotTakenStep),
        typeof(UpdateAuthorDisplayNameStep),
    ])]
    protected UpdateAuthorDisplayNameDelegate UpdateAuthorDisplayName { get; } = default!;

    public override void Configure()
    {
        Put("admin/accounts/{id:guid}/profile");
        Version(1);
        SerializerContext(AuthorsManagementSerializationContext.Default);
        Validator<UpdateAuthorDisplayNameValidator>();
        AllowAnonymous(); // TODO: restrict to admin users once IAM admin accounts exist
        Description(b => b
            .WithTags(ApiTagConstants.Administration)
            .Accepts<UpdateAuthorDisplayNameDto>(MediaTypeNames.Application.Json)
            .Produces<ApiResponseForOpenApi<AuthorProfileDto>>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .Produces<ApiResponse>((int)HttpStatusCode.BadRequest, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(UpdateAuthorDisplayNameDto req, CancellationToken ct)
    {
        var context = new UpdateAuthorDisplayNameContext(Route<Guid>("id"), req, skipDisplayNameCooldown: true);
        var result = await UpdateAuthorDisplayName(context, ct);

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }
}
