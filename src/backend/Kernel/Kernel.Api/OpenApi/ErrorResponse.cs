using VyatStat.Kernel.Api.Responses;

namespace VyatStat.Kernel.Api.OpenApi;

// The shape of every error response (API conventions, "Тело ошибки"), for the OpenAPI contract only: the responses
// themselves are ProblemDetails written by ErrorOrResultExtensions and the ProblemDetails service. The property
// names must stay in step with ProblemDetailsKeys and the keys used there. Members that a response may leave out
// are not required.
sealed class ErrorResponse
{
    public required string Type { get; init; }

    public required string Title { get; init; }

    public required int Status { get; init; }

    public string? Detail { get; init; }

    /// <summary>The error code, by which the client picks the text.</summary>
    public required string Code { get; init; }

    /// <summary>Parameters for the error text.</summary>
    public IReadOnlyDictionary<string, object>? Params { get; init; }

    /// <summary>The validation errors of a <c>400</c> response with <c>Common.Validation</c>.</summary>
    public IReadOnlyList<ValidationErrorItem>? Errors { get; init; }

    public required string TraceId { get; init; }
}
