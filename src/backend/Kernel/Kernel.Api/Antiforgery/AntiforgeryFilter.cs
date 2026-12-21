using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using VyatStat.Kernel.Api.Responses;

namespace VyatStat.Kernel.Api.Antiforgery;

/// <summary>
/// Checks the CSRF token of every request that changes state (<c>POST</c>, <c>PUT</c>, <c>PATCH</c>, <c>DELETE</c>),
/// anonymous ones included (ADR-021). Minimal API checks antiforgery only for forms, and the API takes JSON.
/// </summary>
/// <remarks>Put it on the root <c>/api</c> group of the host. A wrong or missing token is <c>403</c> with <c>Common.Antiforgery</c>.</remarks>
public sealed class AntiforgeryFilter : IEndpointFilter
{
    /// <inheritdoc />
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var httpContext = context.HttpContext;

        if (!HttpMethods.IsGet(httpContext.Request.Method)
            && !HttpMethods.IsHead(httpContext.Request.Method)
            && !HttpMethods.IsOptions(httpContext.Request.Method))
        {
            var antiforgery = httpContext.RequestServices.GetRequiredService<IAntiforgery>();

            if (!await antiforgery.IsRequestValidAsync(httpContext))
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Status = StatusCodes.Status403Forbidden,
                    Extensions = { [ProblemDetailsKeys.Code] = CommonErrorCodes.Antiforgery },
                });
            }
        }

        return await next(context);
    }
}
