using System.Net;
using VyatStat.Kernel.Api.Antiforgery;

namespace VyatStat.FunctionalTests;

// What Angular HttpClient does: copies the readable CSRF cookie to the header of requests that change state.
sealed class CsrfHeaderHandler(CookieContainer cookies) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = cookies.GetCookies(request.RequestUri!)[AntiforgeryTokens.RequestTokenCookieName]?.Value;

        if (request.Method != HttpMethod.Get && token is not null)
        {
            request.Headers.Add(AntiforgeryTokens.HeaderName, token);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
