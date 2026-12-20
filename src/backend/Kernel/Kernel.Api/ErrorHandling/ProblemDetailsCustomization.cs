using Microsoft.AspNetCore.Http;
using VyatStat.Kernel.Api.Responses;

namespace VyatStat.Kernel.Api.ErrorHandling;

// Applied to every ProblemDetails response, including the ones the framework writes itself (404 of an unknown route,
// 405, 401 from authentication): the API conventions say every error response has a code. traceId is added by
// ASP.NET Core.
static class ProblemDetailsCustomization
{
    public static void AddDefaultCode(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        if (problem.Extensions.ContainsKey(ProblemDetailsKeys.Code))
        {
            return;
        }

        var status = problem.Status ?? context.HttpContext.Response.StatusCode;
        problem.Extensions[ProblemDetailsKeys.Code] = CommonErrorCodes.ForStatus(status);
    }
}
