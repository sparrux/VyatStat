using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using VyatStat.Identity.Api.Endpoints.Antiforgery;
using VyatStat.Identity.Api.Endpoints.Sessions;
using VyatStat.Identity.Api.Endpoints.Users;

namespace VyatStat.Identity.Api.Endpoints;

/// <summary>The HTTP endpoints of the Identity module (ADR-012).</summary>
public static class IdentityEndpoints
{
    /// <summary>Maps the module endpoints under <c>/auth</c> and <c>/users</c> of the root <c>/api</c> group.</summary>
    /// <param name="api">The root <c>/api</c> group of the host.</param>
    /// <returns>The same route builder.</returns>
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth").WithTags("Identity");
        var users = api.MapGroup("/users").WithTags("Identity");

        AntiforgeryEndpoint.Map(auth);
        SessionsEndpoint.Map(auth);
        RegistrationEndpoint.Map(auth);
        UsersEndpoint.Map(users);

        return api;
    }
}
