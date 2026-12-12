using snowcoreBlog.Backend.Shared.Core.Utilities;

namespace snowcoreBlog.Backend.Shared.Core.Constants;

/// <summary>
/// Redis keys for the rotating reader refresh-token records. Stored keys are
/// derived from the SHA-256 of the presented refresh token: the raw bearer
/// secret is never persisted. Lives in the shared kernel because admin token
/// management (AdminsManagement) revokes reader sessions directly on the same
/// Redis database — keep the literals identical everywhere.
/// </summary>
public static class ReaderRefreshTokenConstants
{
    public const string RefreshTokenKeyPrefix = "reader-refresh:";
    public const string RefreshTokenLockKeyPrefix = "reader-refresh-lock:";
    public const string UserCurrentRefreshTokenKeyPrefix = "reader-user-refresh:";

    public static string RefreshTokenKey(string refreshToken) =>
        $"{RefreshTokenKeyPrefix}{TokenHasher.Sha256Hex(refreshToken)}";

    public static string RefreshTokenLockKey(string refreshToken) =>
        $"{RefreshTokenLockKeyPrefix}{TokenHasher.Sha256Hex(refreshToken)}";

    public static string UserCurrentRefreshTokenKey(Guid userId) => $"{UserCurrentRefreshTokenKeyPrefix}{userId:N}";
}
