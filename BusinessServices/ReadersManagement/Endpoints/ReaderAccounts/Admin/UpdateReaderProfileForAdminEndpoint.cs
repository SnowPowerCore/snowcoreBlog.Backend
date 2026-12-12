using System.Net;
using System.Net.Mime;
using FastEndpoints;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using MinimalStepifiedSystem.Attributes;
using snowcoreBlog.Backend.ReadersManagement.Context;
using snowcoreBlog.Backend.ReadersManagement.Delegates;
using snowcoreBlog.Backend.ReadersManagement.Steps.ReaderAccount.Profile;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;
using snowcoreBlog.PublicApi.Validation.Dto;

namespace snowcoreBlog.Backend.ReadersManagement.Endpoints.ReaderAccounts.Admin;

/// <summary>
/// Admin: updates the profile of a reader account by entity id. Admin edits
/// bypass the once-per-month nickname cooldown the self-service surface enforces.
/// </summary>
public class UpdateReaderProfileForAdminEndpoint : Endpoint<UpdateReaderProfileDto, ApiResponse?>
{
    public required IOptions<JsonOptions> JsonOptions { get; set; }

    [StepifiedProcess(Steps = [
        typeof(ResolveReaderForProfileUpdateStep),
        typeof(ValidateNickNameChangeAllowedStep),
        typeof(ValidateUpdatedNickNameNotTakenStep),
        typeof(UpdateReaderProfileStep),
    ])]
    protected UpdateReaderProfileDelegate UpdateReaderProfile { get; } = default!;

    public override void Configure()
    {
        Put("admin/accounts/{id:guid}/profile");
        Version(1);
        SerializerContext(ReadersManagementSerializationContext.Default);
        Validator<UpdateReaderProfileValidator>();
        AllowAnonymous(); // TODO: restrict to admin users once IAM admin accounts exist
        Description(b => b
            .WithTags(ApiTagConstants.Administration)
            .Accepts<UpdateReaderProfileDto>(MediaTypeNames.Application.Json)
            .Produces<ApiResponseForOpenApi<ReaderProfileDto>>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .Produces<ApiResponse>((int)HttpStatusCode.BadRequest, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(UpdateReaderProfileDto req, CancellationToken ct)
    {
        var context = new UpdateReaderProfileContext(Route<Guid>("id"), req, skipNickNameCooldown: true);
        var result = await UpdateReaderProfile(context, ct);

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }
}
