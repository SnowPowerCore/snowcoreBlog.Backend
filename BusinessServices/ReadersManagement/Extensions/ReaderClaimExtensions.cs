using System.Security.Claims;
using snowcoreBlog.Backend.Shared.Core.Constants;

namespace snowcoreBlog.Backend.ReadersManagement.Extensions;

public static class ReaderClaimExtensions
{
    public static bool TryGetReaderUserId(this ClaimsPrincipal user, out Guid userId) =>
        Guid.TryParse(user.FindFirstValue(ReaderAccountClaimConstants.ReaderAccountUserIdClaimKey), out userId);
}