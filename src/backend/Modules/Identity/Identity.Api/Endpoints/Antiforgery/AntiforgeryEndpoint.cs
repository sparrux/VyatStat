using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using VyatStat.Kernel.Api.Antiforgery;

namespace VyatStat.Identity.Api.Endpoints.Antiforgery;

static class AntiforgeryEndpoint
{
    public static void Map(RouteGroupBuilder auth)
    {
        auth.MapGet("/antiforgery", GetAntiforgeryToken)
            .AllowAnonymous()
            .WithName("GetAntiforgeryToken")
            .WithSummary("Issues the CSRF token cookies");
    }

    static NoContent GetAntiforgeryToken(HttpContext httpContext)
    {
        AntiforgeryTokens.Issue(httpContext);
        return TypedResults.NoContent();
    }
}
