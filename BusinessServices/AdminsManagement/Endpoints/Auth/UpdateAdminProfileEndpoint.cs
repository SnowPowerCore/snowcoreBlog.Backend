using System.Net;
using System.Net.Mime;
using FastEndpoints;
using MaybeResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using snowcoreBlog.Backend.AdminsManagement.Constants;
using snowcoreBlog.Backend.AdminsManagement.ErrorResults;
using snowcoreBlog.Backend.AdminsManagement.Extensions;
using snowcoreBlog.Backend.AdminsManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;
using snowcoreBlog.PublicApi.Validation.Dto;

namespace snowcoreBlog.Backend.AdminsManagement.Endpoints.Auth;

/// <summary>
/// Admin: updates the own profile (nickname, names, bio, phone, avatar).
/// The nickname change is rate-limited to one per rolling month; email is not
/// editable here (admins change it through the invite flow only).
/// </summary>
public class UpdateAdminProfileEndpoint(IAdminRepository adminRepository) : Endpoint<UpdateAdminProfileDto, ApiResponse?>
{
    public required IOptions<JsonOptions> JsonOptions { get; set; }

    public override void Configure()
    {
        Put("me/profile");
        Version(1);
        SerializerContext(AdminsManagementSerializationContext.Default);
        Validator<UpdateAdminProfileValidator>();
        Claims(AdminClaimConstants.AdminAccountClaimKey);
        Description(b => b
            .WithTags(ApiTagConstants.Administration)
            .Accepts<UpdateAdminProfileDto>(MediaTypeNames.Application.Json)
            .Produces<ApiResponseForOpenApi<AdminProfileDto>>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .Produces<ApiResponse>((int)HttpStatusCode.BadRequest, MediaTypeNames.Application.Json)
            .Produces<ApiResponse>((int)HttpStatusCode.NotFound, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(UpdateAdminProfileDto req, CancellationToken ct)
    {
        IMaybe<AdminProfileDto>? result;
        var admin = await adminRepository.GetByIdAsync(User.GetAdminId(), ct);

        if (admin is not { IsActive: true })
        {
            result = AdminNotExistsOrInactiveError<AdminProfileDto>.Create(
                "Admin account not found or inactive.");
        }
        else
        {
            var requestedNickName = req.NickName.Trim();
            var nickNameChanged = !string.Equals(admin.NickName, requestedNickName, StringComparison.Ordinal);

            result = nickNameChanged && !IsNickNameChangeAllowed(admin.NickNameChangedAtUtc)
                ? RestrictedNickNameChange(admin.NickNameChangedAtUtc)
                : await PersistAsync(admin, requestedNickName, nickNameChanged, req, ct);
        }

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }

    private static bool IsNickNameChangeAllowed(DateTime? nickNameChangedAtUtc)
    {
        if (nickNameChangedAtUtc is not { } lastChangedAtUtc)
        {
            return true;
        }

        return (DateTime.UtcNow - lastChangedAtUtc).TotalDays >= ProfileEditConstants.NickNameCooldownDays;
    }

    private static IMaybe<AdminProfileDto> RestrictedNickNameChange(DateTime? nickNameChangedAtUtc)
    {
        var lastChangedAtUtc = nickNameChangedAtUtc ?? DateTime.UtcNow;
        var nextAllowedAtUtc = lastChangedAtUtc.AddDays(ProfileEditConstants.NickNameCooldownDays);
        return AdminNickNameChangeRestrictedError<AdminProfileDto>.Create(
            $"The nickname can be changed only once every {ProfileEditConstants.NickNameCooldownDays} days. " +
            $"The next change is possible after {nextAllowedAtUtc:yyyy-MM-dd} (UTC).");
    }

    private async Task<IMaybe<AdminProfileDto>> PersistAsync(
        Core.Entities.Admin.AdminEntity admin, string requestedNickName, bool nickNameChanged, UpdateAdminProfileDto req, CancellationToken ct)
    {
        var updated = admin with
        {
            NickName = requestedNickName,
            FirstName = req.FirstName.Trim(),
            LastName = req.LastName.Trim(),
            Bio = req.Bio.Trim(),
            PhoneNumber = req.PhoneNumber.Trim(),
            AvatarDocumentId = req.AvatarDocumentId,
            NickNameChangedAtUtc = nickNameChanged ? DateTime.UtcNow : admin.NickNameChangedAtUtc
        };

        var saved = await adminRepository.AddOrUpdateAsync(updated, updated.Id, saveChange: true, token: ct);
        if (saved is default(Core.Entities.Admin.AdminEntity))
        {
            return AdminProfileUnableToUpdateError<AdminProfileDto>.Create(
                "Admin profile could not be saved.");
        }

        return Maybe.Create(saved.ToProfileDto());
    }
}
