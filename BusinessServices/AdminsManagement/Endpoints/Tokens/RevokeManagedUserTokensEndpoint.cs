using System.Net;
using System.Net.Mime;
using FastEndpoints;
using MaybeResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using snowcoreBlog.Backend.AdminsManagement.Constants;
using snowcoreBlog.Backend.Infrastructure.Utilities;
using snowcoreBlog.Backend.Shared.Core.Constants;
using snowcoreBlog.Backend.Shared.Core.Tokens;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;
using StackExchange.Redis;

namespace snowcoreBlog.Backend.AdminsManagement.Endpoints.Tokens;

/// <summary>
/// Admin: revokes every live access token of one user (kind-scoped). For
/// readers this is the "log this user out everywhere" action — their next
/// presentation of any access token is rejected by the gateway, and the
/// rotating refresh record + session pointer are destroyed so the refresh
/// cookie cannot silently mint a new access token.
/// </summary>
public class RevokeManagedUserTokensEndpoint(TokenRevocationRegistry tokenRevocationRegistry,
                                             IConnectionMultiplexer redis) : Endpoint<RevokeManagedUserTokensRequestDto, ApiResponse?>
{
    public required IOptions<JsonOptions> JsonOptions { get; set; }

    public override void Configure()
    {
        Post("admin/tokens/revoke-user");
        Version(1);
        SerializerContext(AdminsManagementSerializationContext.Default);
        Claims(AdminClaimConstants.AdminAccountClaimKey);
        Description(b => b
            .WithTags(ApiTagConstants.Administration)
            .Accepts<RevokeManagedUserTokensRequestDto>(MediaTypeNames.Application.Json)
            .Produces<ApiResponse>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(RevokeManagedUserTokensRequestDto req, CancellationToken ct)
    {
        if (!string.Equals(req.Kind, TokenRevocationConstants.ReaderKind, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(req.Kind, TokenRevocationConstants.AdminKind, StringComparison.OrdinalIgnoreCase))
        {
            await Send.ResponseAsync(
                ErrorResponseUtilities.ApiResponseWithErrors(
                    [$"Unknown token kind '{req.Kind}'. Supported values: '{TokenRevocationConstants.ReaderKind}', '{TokenRevocationConstants.AdminKind}'."],
                    (int)HttpStatusCode.BadRequest),
                (int)HttpStatusCode.BadRequest,
                ct);
            return;
        }

        if (req.UserId == Guid.Empty)
        {
            await Send.ResponseAsync(
                ErrorResponseUtilities.ApiResponseWithErrors(["UserId is required."], (int)HttpStatusCode.BadRequest),
                (int)HttpStatusCode.BadRequest,
                ct);
            return;
        }

        var kind = string.Equals(req.Kind, TokenRevocationConstants.AdminKind, StringComparison.OrdinalIgnoreCase)
            ? TokenKind.Admin
            : TokenKind.Reader;

        var revokedCount = await tokenRevocationRegistry.RevokeUserAsync(kind, req.UserId, ct);

        if (kind == TokenKind.Reader)
        {
            // Readers also lose their rotating refresh session: the
            // single-session pointer invariant means exactly one refresh
            // record per user — delete record + lock + pointer.
            var db = redis.GetDatabase();
            var pointerKey = ReaderRefreshTokenConstants.UserCurrentRefreshTokenKey(req.UserId);
            var pointer = await db.StringGetAsync(pointerKey);
            if (pointer.HasValue && !string.IsNullOrWhiteSpace(pointer.ToString()))
            {
                await db.KeyDeleteAsync(ReaderRefreshTokenConstants.RefreshTokenKey(pointer.ToString()));
                await db.KeyDeleteAsync(ReaderRefreshTokenConstants.RefreshTokenLockKey(pointer.ToString()));
            }

            await db.KeyDeleteAsync(pointerKey);
        }

        var result = Maybe.Create(new RevokeManagedTokensResultDto { RevokedCount = revokedCount });

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }
}
