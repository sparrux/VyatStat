using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace VyatStat.Kernel.Api.Antiforgery;

/// <summary>The CSRF tokens of the double-submit scheme (ADR-021).</summary>
public static class AntiforgeryTokens
{
    /// <summary>The server half of the token, an HttpOnly cookie.</summary>
    public const string CookieName = "__Host-VyatStat.Antiforgery";

    /// <summary>The cookie the client script reads the request token from.</summary>
    public const string RequestTokenCookieName = "XSRF-TOKEN";

    /// <summary>The header the client sends the request token in; Angular <c>HttpClient</c> uses this name.</summary>
    public const string HeaderName = "X-XSRF-TOKEN";

    /// <summary>
    /// Issues a new token pair: the server cookie and the readable <see cref="RequestTokenCookieName"/> cookie.
    /// </summary>
    /// <remarks>The token is bound to the user, so the sign-in and sign-out responses issue a new one too.</remarks>
    /// <param name="httpContext">The current request.</param>
    public static void Issue(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        var antiforgery = httpContext.RequestServices.GetRequiredService<IAntiforgery>();
        var tokens = antiforgery.GetAndStoreTokens(httpContext);

        httpContext.Response.Cookies.Append(
            RequestTokenCookieName,
            tokens.RequestToken!,
            new CookieOptions
            {
                HttpOnly = false,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = "/",
            });
    }
}
