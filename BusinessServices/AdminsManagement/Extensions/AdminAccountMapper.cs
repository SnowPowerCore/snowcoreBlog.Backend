using Riok.Mapperly.Abstractions;
using snowcoreBlog.Backend.AdminsManagement.Core.Entities.Admin;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.AdminsManagement.Extensions;

[Mapper]
public static partial class AdminAccountMapper
{
    public static partial AdminDto ToDto(this AdminEntity entity);

    public static partial AdminInviteDto ToDto(this AdminInviteEntity entity);

    public static partial AdminProfileDto ToProfileDto(this AdminEntity entity);
}
