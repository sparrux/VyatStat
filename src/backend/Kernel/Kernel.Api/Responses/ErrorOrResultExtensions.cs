using ErrorOr;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using VyatStat.Kernel.Application.Pipeline;

namespace VyatStat.Kernel.Api.Responses;

/// <summary>
/// Turns the <see cref="ErrorOr{TValue}"/> result of a command or query into a typed HTTP result (ADR-012), by the
/// status table of the API conventions. Endpoints never build <see cref="ProblemDetails"/> themselves.
/// </summary>
public static class ErrorOrResultExtensions
{
    const string ParamsKey = "params";
    const string ErrorsKey = "errors";

    /// <summary>
    /// <c>200 OK</c> with the value as the body, or the error response.
    /// </summary>
    /// <typeparam name="TValue">The response body type, usually a read model.</typeparam>
    /// <param name="result">The result of the command or query.</param>
    /// <returns>The typed result.</returns>
    public static Results<Ok<TValue>, ProblemHttpResult> ToOk<TValue>(this ErrorOr<TValue> result) =>
        result.IsError ? result.Errors.ToProblem() : TypedResults.Ok(result.Value);

    /// <summary>
    /// <c>201 Created</c> with the <c>Location</c> header and the body <c>{ "id": "..." }</c>, or the error response.
    /// </summary>
    /// <param name="result">The result of a command that returns the id of the created resource.</param>
    /// <param name="location">Builds the URL of the created resource from its id.</param>
    /// <returns>The typed result.</returns>
    public static Results<Created<CreatedResponse>, ProblemHttpResult> ToCreated(
        this ErrorOr<Guid> result,
        Func<Guid, string> location)
    {
        ArgumentNullException.ThrowIfNull(location);

        return result.IsError
            ? result.Errors.ToProblem()
            : TypedResults.Created(location(result.Value), new CreatedResponse(result.Value));
    }

    /// <summary>
    /// <c>204 No Content</c>, or the error response.
    /// </summary>
    /// <typeparam name="TValue">The result type, usually <see cref="Success"/>; the value is not sent.</typeparam>
    /// <param name="result">The result of the command.</param>
    /// <returns>The typed result.</returns>
    public static Results<NoContent, ProblemHttpResult> ToNoContent<TValue>(this ErrorOr<TValue> result) =>
        result.IsError ? result.Errors.ToProblem() : TypedResults.NoContent();

    /// <summary>
    /// The error response for <paramref name="errors"/>.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>All errors are <see cref="ErrorType.Validation"/>: <c>400</c> with <c>Common.Validation</c> and every
    /// error in <c>errors</c>.</item>
    /// <item>Otherwise the first error that is not a validation error decides: its type gives the status, its code and
    /// metadata go to <c>code</c> and <c>params</c>.</item>
    /// <item><see cref="ErrorType.Failure"/>, <see cref="ErrorType.Unexpected"/> and unknown types: <c>500</c> with
    /// <c>Common.Unexpected</c> and no details.</item>
    /// </list>
    /// </remarks>
    /// <param name="errors">The errors of a failed result; must not be empty.</param>
    /// <returns>The <c>application/problem+json</c> result.</returns>
    public static ProblemHttpResult ToProblem(this IReadOnlyList<Error> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        if (errors.Count == 0)
        {
            throw new ArgumentException("A problem response needs at least one error.", nameof(errors));
        }

        if (errors.All(error => error.Type == ErrorType.Validation))
        {
            return ValidationProblem(errors);
        }

        var error = errors.First(item => item.Type != ErrorType.Validation);

        return error.Type switch
        {
            ErrorType.Unauthorized => Problem(StatusCodes.Status401Unauthorized, error),
            ErrorType.Forbidden => Problem(StatusCodes.Status403Forbidden, error),
            ErrorType.NotFound => Problem(StatusCodes.Status404NotFound, error),
            ErrorType.Conflict => Problem(StatusCodes.Status409Conflict, error),
            _ => UnexpectedProblem(),
        };
    }

    static ProblemHttpResult ValidationProblem(IEnumerable<Error> errors)
    {
        var items = errors
            .Select(error => new ValidationErrorItem(FieldOf(error), error.Code, ParamsOf(error)))
            .ToList();

        return TypedResults.Problem(new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Extensions =
            {
                [ProblemDetailsKeys.Code] = CommonErrorCodes.Validation,
                [ErrorsKey] = items,
            },
        });
    }

    static ProblemHttpResult Problem(int status, Error error) =>
        TypedResults.Problem(new ProblemDetails
        {
            Status = status,
            Extensions =
            {
                [ProblemDetailsKeys.Code] = error.Code,
                [ParamsKey] = ParamsOf(error),
            },
        });

    static ProblemHttpResult UnexpectedProblem() =>
        TypedResults.Problem(new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Extensions = { [ProblemDetailsKeys.Code] = CommonErrorCodes.Unexpected },
        });

    static string FieldOf(Error error) =>
        error.Metadata?.GetValueOrDefault(ErrorMetadataKeys.Field) as string ?? string.Empty;

    static Dictionary<string, object> ParamsOf(Error error) =>
        error.Metadata?
            .Where(item => item.Key != ErrorMetadataKeys.Field)
            .ToDictionary(item => item.Key, item => item.Value)
        ?? [];
}
