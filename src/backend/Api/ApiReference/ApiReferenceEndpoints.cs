using Scalar.AspNetCore;
using VyatStat.Kernel.Api.Antiforgery;

namespace VyatStat.Api.ApiReference;

/// <summary>The OpenAPI document and the Scalar UI, for development only.</summary>
static class ApiReferenceEndpoints
{
    const string ConfigurationPath = "/scalar-config.js";

    // Scalar does not copy the CSRF cookie to the header like Angular HttpClient does (ADR-021), so every request that
    // changes state would get 403. A header set by hand stays, to try a wrong token.
    const string Configuration =
        $$"""
        const readToken = () => document.cookie
          .split('; ')
          .find((cookie) => cookie.startsWith('{{AntiforgeryTokens.RequestTokenCookieName}}='))
          ?.slice('{{AntiforgeryTokens.RequestTokenCookieName}}='.length)

        export default {
          onBeforeRequest: async ({ request, requestBuilder }) => {
            if (['GET', 'HEAD', 'OPTIONS'].includes(request.method)
              || requestBuilder.headers.has('{{AntiforgeryTokens.HeaderName}}')) {
              return
            }

            // A new token each time: the old one stops working when the session ends.
            await fetch('/api/auth/antiforgery')
            requestBuilder.headers.set('{{AntiforgeryTokens.HeaderName}}', readToken() ?? '')
          },
        }
        """;

    /// <summary>Maps the document, the UI and the script that sends the CSRF token from the UI.</summary>
    /// <param name="app">The route builder of the host.</param>
    public static void MapApiReference(this IEndpointRouteBuilder app)
    {
        app.MapOpenApi();
        app.MapGet(ConfigurationPath, () => TypedResults.Text(Configuration, "text/javascript"))
            .ExcludeFromDescription();
        app.MapScalarApiReference(options => options.WithJavaScriptConfiguration(ConfigurationPath));
    }
}
