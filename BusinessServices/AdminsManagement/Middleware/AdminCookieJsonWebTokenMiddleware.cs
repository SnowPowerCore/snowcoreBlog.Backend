using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using snowcoreBlog.Backend.Shared.Core.Constants;

namespace snowcoreBlog.Backend.AdminsManagement.Middleware;

/// <summary>
/// Admin twin of the shared <c>UserCookieJsonWebTokenMiddleware</c> (Readers/Authors/Articles):
/// lifts the admin access-token cookie into the Authorization request header so the
/// JWT bearer handler can authenticate it. MUST run before UseAuthentication — cookie
/// auth is the only transport the admin portal has (its host-side Apizr managers forward
/// the browser Cookie header, there is no Authorization header to begin with).
/// </summary>
public class AdminCookieJsonWebTokenMiddleware : IMiddleware
{
    private const string XContentTypeOptionsHeaderValue = "nosniff";
    private const string XXSSProtectionHeaderValue = "1";
    private const string XFrameOptionsHeaderValue = "DENY";

    public Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        context.Response.Headers.Append(HeaderNames.XContentTypeOptions, XContentTypeOptionsHeaderValue);
        context.Response.Headers.Append(HeaderNames.XXSSProtection, XXSSProtectionHeaderValue);
        context.Response.Headers.Append(HeaderNames.XFrameOptions, XFrameOptionsHeaderValue);

        var token = context.Request.Cookies[AuthCookieConstants.AdminAccessTokenCookieName];
        if (!string.IsNullOrWhiteSpace(token) &&
            !context.Request.Headers.ContainsKey(HeaderNames.Authorization))
        {
            context.Request.Headers[HeaderNames.Authorization] = $"{JwtBearerDefaults.AuthenticationScheme} {token}";
        }

        return next(context);
    }
}
