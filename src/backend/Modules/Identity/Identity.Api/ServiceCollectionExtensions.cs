using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace VyatStat.Identity.Api;

/// <summary>Registers the HTTP part of the Identity module in the host.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>The session cookie.</summary>
    public const string SessionCookieName = "__Host-VyatStat.Session";

    /// <summary>
    /// Adds authentication by the session cookie (ADR-021) and authorization: 30 days, prolonged while the user is
    /// active; a request without a session gets <c>401</c> and a forbidden one <c>403</c>, without redirects.
    /// </summary>
    /// <param name="services">The service collection of the host.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddIdentityApi(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services
            .AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddCookie(IdentityConstants.ApplicationScheme, options =>
            {
                options.Cookie.Name = SessionCookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.ExpireTimeSpan = TimeSpan.FromDays(30);
                options.SlidingExpiration = true;

                // Rejects the cookies issued before the security stamp changed.
                options.Events.OnValidatePrincipal = SecurityStampValidator.ValidatePrincipalAsync;
                options.Events.OnRedirectToLogin = context => Respond(context, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => Respond(context, StatusCodes.Status403Forbidden);
            })
            // Not used, but the security stamp check signs out of this scheme too when it rejects a session, and
            // fails if the scheme does not exist.
            .AddCookie(IdentityConstants.TwoFactorRememberMeScheme);
        services.AddAuthorization();

        return services;
    }

    // Only the status: the status code pages of the Kernel write the ProblemDetails body with the common code.
    static Task Respond(RedirectContext<CookieAuthenticationOptions> context, int status)
    {
        context.Response.StatusCode = status;
        return Task.CompletedTask;
    }
}
