namespace snowcoreBlog.Backend.Shared.Core.Tokens;

/// <summary>
/// Kind of managed access token. Authors share reader tokens (the author
/// surface rides the reader claim set), so there is no separate author kind.
/// </summary>
public enum TokenKind
{
    Reader = 0,
    Admin = 1
}
