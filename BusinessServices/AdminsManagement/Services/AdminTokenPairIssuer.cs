using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using snowcoreBlog.Backend.AdminsManagement.Constants;
using snowcoreBlog.Backend.AdminsManagement.Options;
using snowcoreBlog.Backend.Shared.Core.Constants;
using snowcoreBlog.Backend.Shared.Core.Tokens;
using snowcoreBlog.Backend.AdminsManagement.Core.Entities.Admin;

namespace snowcoreBlog.Backend.AdminsManagement.Services;

/// <summary>
/// Mints admin access tokens (gateway AdminScheme: issuer "admin", admin
/// signing key) and attaches the admin auth cookie. Unlike readers, admins
/// have NO rotating refresh token in this prototype вЂ” the access cookie is
/// the single credential and is simply re-obtained via a fresh login link.
/// Token creation mirrors the gateway JwtTokenCreator symmetric branch.
/// </summary>
public sealed class AdminTokenPairIssuer(
    IHttpContextAccessor httpContextAccessor,
    TokenRevocationRegistry tokenRevocationRegistry,
    IOptions<AdminIssuerSigningKeyOptions> signingKey,
    IOptions<AdminsManagementOptions> options)
{
    public async Task<string> IssueAndSetCookieAsync(AdminEntity admin, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(options.Value.AccessTokenValidityDurationInMinutes);
        var tokenId = Guid.NewGuid().ToString("N");

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = AdminSecurityConstants.AdminIssuer,
            IssuedAt = now,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.ASCII.GetBytes(signingKey.Value.Value)),
                SecurityAlgorithms.HmacSha256Signature),
            Subject = new ClaimsIdentity(
            [
                new Claim(AdminClaimConstants.AdminUserIdClaimKey, admin.Id.ToString()),
                new Claim(AdminClaimConstants.AdminEmailClaimKey, admin.Email),
                new Claim(AdminClaimConstants.AdminAccountClaimKey, AdminClaimConstants.AdminAccountClaimValue),
                new Claim(JwtRegisteredClaimNames.Jti, tokenId),
            ]),
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);

        // Track the token in the revocation registry: only the random jti and
        // non-secret metadata are stored, never token material.
        await tokenRevocationRegistry.RegisterAsync(TokenKind.Admin, admin.Id, tokenId,
            new DateTimeOffset(expiresAt, TimeSpan.Zero), cancellationToken);

        httpContextAccessor.HttpContext?.Response.Cookies.Append(
            AuthCookieConstants.AdminAccessTokenCookieName,
            token,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Expires = expiresAt,
            });

        return token;
    }

    public void ClearCookie()
    {
        httpContextAccessor.HttpContext?.Response.Cookies.Delete(AuthCookieConstants.AdminAccessTokenCookieName);
    }
}
