using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using VyatStat.Identity.Application.Features.Users.Abstractions;
using VyatStat.Kernel.Api.Responses;

namespace VyatStat.Identity.Api.Endpoints;

/// <summary>
/// Closes endpoints to a user who has registered but has not given a nickname yet: <c>403</c> with
/// <c>Identity.Nickname.NotGiven</c>. Other users would see an empty name in the lists (USE_CASES).
/// </summary>
/// <remarks>
/// The host puts it on the endpoints of the other modules. They must require authorization. The nickname is read from
/// the database: a claim in the cookie would be stale in the other sessions of the user.
/// </remarks>
public sealed class NicknameFilter : IEndpointFilter
{
    /// <inheritdoc />
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var httpContext = context.HttpContext;
        var nickname = httpContext.RequestServices.GetRequiredService<INicknameCheck>();
        var result = await nickname.Check(httpContext.RequestAborted);

        return result.IsError ? result.Errors.ToProblem() : await next(context);
    }
}
