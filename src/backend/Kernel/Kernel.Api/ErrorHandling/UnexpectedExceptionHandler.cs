using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VyatStat.Kernel.Api.Responses;

namespace VyatStat.Kernel.Api.ErrorHandling;

// The global exception handler: an exception is a programming error or an infrastructure failure (ADR-011), so the
// client gets 500 with Common.Unexpected and the details go to the logs only. In Development the message is shown
// in detail to help debugging. A request the framework cannot read gets its own 4xx status instead.
sealed partial class UnexpectedExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<UnexpectedExceptionHandler> logger
) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // The client went away: there is nobody to answer, and it is not an error of the service.
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            return false;
        }

        // A request the framework cannot read (malformed JSON, a wrong parameter). In Development Minimal API throws
        // it instead of answering 400, so it is answered here the same way in every environment.
        var status = exception is BadHttpRequestException badRequest
            ? badRequest.StatusCode
            : StatusCodes.Status500InternalServerError;

        if (status >= StatusCodes.Status500InternalServerError)
        {
            LogUnhandled(logger, exception, httpContext.Request.Method, httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Detail = environment.IsDevelopment() ? exception.Message : null,
                Extensions = { [ProblemDetailsKeys.Code] = CommonErrorCodes.ForStatus(status) },
            },
        });
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception while processing {Method} {Path}")]
    static partial void LogUnhandled(ILogger logger, Exception exception, string method, PathString path);
}
