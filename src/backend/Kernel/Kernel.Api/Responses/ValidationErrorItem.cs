namespace VyatStat.Kernel.Api.Responses;

/// <summary>
/// One item of <c>errors</c> in a <c>400</c> validation response (API conventions, "Ошибки валидации").
/// </summary>
/// <param name="Field">
/// Path of the field in the request JSON in camelCase; empty if the error is not about one field.
/// </param>
/// <param name="Code">The error code, by which the client picks the text.</param>
/// <param name="Params">Parameters for the error text.</param>
public sealed record ValidationErrorItem(string Field, string Code, IReadOnlyDictionary<string, object> Params);
