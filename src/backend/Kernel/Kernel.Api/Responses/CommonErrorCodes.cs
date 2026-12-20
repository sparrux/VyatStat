using Microsoft.AspNetCore.Http;

namespace VyatStat.Kernel.Api.Responses;

/// <summary>
/// Error codes that belong to no module (API conventions, "Коды ошибок"). They are part of the API contract.
/// </summary>
public static class CommonErrorCodes
{
    /// <summary>
    /// The request has validation errors; the list is in <c>errors</c>.
    /// </summary>
    public const string Validation = "Common.Validation";

    /// <summary>
    /// The request cannot be read: malformed JSON, a wrong route parameter, another <c>4xx</c> without its own code.
    /// </summary>
    public const string BadRequest = "Common.BadRequest";

    /// <summary>
    /// There is no valid session (<c>401</c>).
    /// </summary>
    public const string Unauthorized = "Common.Unauthorized";

    /// <summary>
    /// The action is not allowed (<c>403</c>) and no module code applies.
    /// </summary>
    public const string Forbidden = "Common.Forbidden";

    /// <summary>
    /// The CSRF token of a request that changes state is wrong or missing (<c>403</c>, ADR-021).
    /// </summary>
    public const string Antiforgery = "Common.Antiforgery";

    /// <summary>
    /// The route or resource does not exist (<c>404</c>) and no module code applies.
    /// </summary>
    public const string NotFound = "Common.NotFound";

    /// <summary>
    /// The route exists, but not for this HTTP method (<c>405</c>).
    /// </summary>
    public const string MethodNotAllowed = "Common.MethodNotAllowed";

    /// <summary>
    /// An unexpected error; details are only in the logs.
    /// </summary>
    public const string Unexpected = "Common.Unexpected";

    /// <summary>
    /// The common code for an error response that has no code of its own, by its HTTP status.
    /// </summary>
    /// <param name="status">The HTTP status code of the response.</param>
    /// <returns>The error code.</returns>
    public static string ForStatus(int status) => status switch
    {
        StatusCodes.Status401Unauthorized => Unauthorized,
        StatusCodes.Status403Forbidden => Forbidden,
        StatusCodes.Status404NotFound => NotFound,
        StatusCodes.Status405MethodNotAllowed => MethodNotAllowed,
        >= StatusCodes.Status500InternalServerError => Unexpected,
        _ => BadRequest,
    };
}
