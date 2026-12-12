using System.Net;
using System.Net.Mime;
using FastEndpoints;
using MaybeResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using snowcoreBlog.Backend.AdminsManagement.Constants;
using snowcoreBlog.Backend.Infrastructure.Utilities;
using snowcoreBlog.Backend.Shared.Core.Tokens;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;

namespace snowcoreBlog.Backend.AdminsManagement.Endpoints.Tokens;

/// <summary>
/// Admin: revokes a single access token by its jti identifier. The gateway
/// rejects the token on its next presentation; the marker self-expires with
/// the token's remaining lifetime.
/// </summary>
public class RevokeManagedTokenEndpoint(TokenRevocationRegistry tokenRevocationRegistry) : Endpoint<RevokeManagedTokenRequestDto, ApiResponse?>
{
    public required IOptions<JsonOptions> JsonOptions { get; set; }

    public override void Configure()
    {
        Post("admin/tokens/revoke");
        Version(1);
        SerializerContext(AdminsManagementSerializationContext.Default);
        Claims(AdminClaimConstants.AdminAccountClaimKey);
        Description(b => b
            .WithTags(ApiTagConstants.Administration)
            .Accepts<RevokeManagedTokenRequestDto>(MediaTypeNames.Application.Json)
            .Produces<ApiResponse>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(RevokeManagedTokenRequestDto req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.TokenId))
        {
            await Send.ResponseAsync(
                ErrorResponseUtilities.ApiResponseWithErrors(["TokenId is required."], (int)HttpStatusCode.BadRequest),
                (int)HttpStatusCode.BadRequest,
                ct);
            return;
        }

        var revokedCount = await tokenRevocationRegistry.RevokeAsync(req.TokenId, ct);
        var result = Maybe.Create(new RevokeManagedTokensResultDto { RevokedCount = revokedCount });

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }
}
