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
    /// An unexpected error; details are only in the logs.
    /// </summary>
    public const string Unexpected = "Common.Unexpected";
}
