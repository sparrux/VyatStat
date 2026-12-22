using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using VyatStat.Events.Api.Endpoints.Events;
using VyatStat.Events.Api.Endpoints.Members;
using VyatStat.Events.Api.Endpoints.Registrations;
using VyatStat.Events.Api.Endpoints.Roles;

namespace VyatStat.Events.Api.Endpoints;

/// <summary>The HTTP endpoints of the Events module (ADR-012).</summary>
public static class EventsEndpoints
{
    /// <summary>Maps the module endpoints under <c>/events</c> of the root <c>/api</c> group.</summary>
    /// <param name="api">The root <c>/api</c> group of the host.</param>
    /// <returns>The same route builder.</returns>
    public static IEndpointRouteBuilder MapEventsEndpoints(this IEndpointRouteBuilder api)
    {
        var events = api.MapGroup("/events").WithTags("Events");

        EventEndpoint.Map(events);
        EventLifecycleEndpoint.Map(events);
        RegistrationStatusEndpoint.Map(events);
        RegistrationsEndpoint.Map(events);
        MembersEndpoint.Map(events);
        RolesEndpoint.Map(events);

        return api;
    }
}
