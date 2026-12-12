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

namespace snowcoreBlog.Backend.AdminsManagement.Endpoints.Tokens;

/// <summary>
/// Admin: lists live access tokens tracked in the revocation registry
/// (reader tokens cover authors — authors ride the reader claim set).
/// Optional kind ("reader" | "admin") and userId filters, paged.
/// Only jti identifiers and non-secret metadata are exposed — never token
/// material.
/// </summary>
public class ListManagedTokensEndpoint(TokenRevocationRegistry tokenRevocationRegistry) : EndpointWithoutRequest<ApiResponse?>
{
    public required IOptions<JsonOptions> JsonOptions { get; set; }

    public override void Configure()
    {
        Get("admin/tokens");
        Version(1);
        SerializerContext(AdminsManagementSerializationContext.Default);
        Claims(AdminClaimConstants.AdminAccountClaimKey);
        Description(b => b
            .WithTags(ApiTagConstants.Administration)
            .Produces<ApiResponseForOpenApi<List<ManagedTokenAdminDto>>>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var kindQuery = Query<string?>("kind", isRequired: false);
        var userIdQuery = Query<Guid?>("userId", isRequired: false);
        var page = Math.Max(1, Query<int?>("page", isRequired: false) ?? 1);
        var pageSize = Math.Clamp(Query<int?>("pageSize", isRequired: false) ?? 25, 1, 100);

        TokenKind? kind = null;
        if (!string.IsNullOrWhiteSpace(kindQuery))
        {
            if (string.Equals(kindQuery, TokenRevocationConstants.ReaderKind, StringComparison.OrdinalIgnoreCase))
            {
                kind = TokenKind.Reader;
            }
            else if (string.Equals(kindQuery, TokenRevocationConstants.AdminKind, StringComparison.OrdinalIgnoreCase))
            {
                kind = TokenKind.Admin;
            }
            else
            {
                await Send.ResponseAsync(
                    ErrorResponseUtilities.ApiResponseWithErrors(
                        [$"Unknown token kind '{kindQuery}'. Supported values: '{TokenRevocationConstants.ReaderKind}', '{TokenRevocationConstants.AdminKind}'."],
                        (int)HttpStatusCode.BadRequest),
                    (int)HttpStatusCode.BadRequest,
                    ct);
                return;
            }
        }

        // Filtering happens after the (skip, take) window is cut from the live
        // set; with mixed kinds a kind-filtered page can hold fewer items than
        // pageSize even when more matching tokens exist on later pages. The
        // portal-scale token counts make this trade-off acceptable.
        var records = await tokenRevocationRegistry.ListAsync(
            kind, userIdQuery, skip: (page - 1) * pageSize, take: pageSize, token: ct);

        var items = records.Select(static r => new ManagedTokenAdminDto
        {
            Kind = TokenRevocationRegistry.ToKindString(r.Kind),
            UserId = r.UserId,
            TokenId = r.TokenId,
            ExpiresAtUtc = r.ExpiresAtUtc
        }).ToList();

        var result = Maybe.Create(items);

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }
}
