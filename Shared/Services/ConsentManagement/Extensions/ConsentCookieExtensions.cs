using Microsoft.AspNetCore.Http;
using snowcoreBlog.PublicApi.Constants;

namespace snowcoreBlog.Backend.ConsentManagement.Extensions;

public static class ConsentCookieExtensions
{
    /// <summary>
    /// Reads the pseudonymous consent identifier from the consent cookie.
    /// Returns <c>null</c> when the cookie is absent or malformed — the
    /// visitor then simply has no consent decision yet.
    /// </summary>
    public static Guid? ReadConsentId(this IRequestCookieCollection cookies)
    {
        var value = cookies[CookieConsentConstants.CookieName];

        return Guid.TryParse(value, out var consentId) ? consentId : null;
    }

    /// <summary>
    /// Issues the consent cookie. It stores ONLY the pseudonymous consent id,
    /// so it is treated as strictly necessary: HttpOnly, Secure, Strict and
    /// never used for tracking.
    /// </summary>
    public static void SetConsentCookie(this HttpResponse response, Guid consentId)
    {
        response.Cookies.Append(
            CookieConsentConstants.CookieName,
            consentId.ToString("D"),
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                IsEssential = true,
                Expires = DateTimeOffset.UtcNow.AddDays(CookieConsentConstants.CookieMaxAgeDays)
            });
    }
}