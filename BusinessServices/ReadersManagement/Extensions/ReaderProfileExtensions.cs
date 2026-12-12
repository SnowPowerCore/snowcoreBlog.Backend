namespace snowcoreBlog.Backend.ReadersManagement.Extensions;

public static class ReaderProfileExtensions
{
    public static PublicApi.BusinessObjects.Dto.ReaderProfileDto ToProfileDto(this Core.Entities.Reader.ReaderEntity entity) => new()
    {
        Id = entity.Id,
        UserId = entity.UserId,
        NickName = entity.NickName,
        FirstName = entity.FirstName,
        LastName = entity.LastName,
        Bio = entity.Bio,
        PhoneNumber = entity.PhoneNumber,
        AvatarDocumentId = entity.AvatarDocumentId,
        NickNameChangedAtUtc = entity.NickNameChangedAtUtc
    };
}
