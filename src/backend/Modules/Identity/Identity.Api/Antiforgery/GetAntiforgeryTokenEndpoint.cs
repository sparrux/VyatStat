using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using VyatStat.Kernel.Api.Antiforgery;

namespace VyatStat.Identity.Api.Antiforgery;

// GET /api/auth/antiforgery: the client calls it on startup to get the XSRF-TOKEN cookie (ADR-021).
static class GetAntiforgeryTokenEndpoint
{
    public static void Map(RouteGroupBuilder auth) =>
        auth.MapGet("/antiforgery", Handle)
            .WithName("GetAntiforgeryToken")
            .WithSummary("Issues the CSRF token cookies");

    static NoContent Handle(HttpContext httpContext)
    {
        AntiforgeryTokens.Issue(httpContext);
        return TypedResults.NoContent();
    }
}
