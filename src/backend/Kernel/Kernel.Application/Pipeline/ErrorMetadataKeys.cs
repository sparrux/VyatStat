namespace VyatStat.Kernel.Application.Pipeline;

/// <summary>
/// Reserved keys in <c>Error.Metadata</c>. Every other key is a parameter for the error text (<c>params</c> in the
/// API response).
/// </summary>
public static class ErrorMetadataKeys
{
    /// <summary>
    /// Path of the invalid field in the request JSON, in camelCase with dots and indexes:
    /// <c>schedule.endsAt</c>, <c>roles[0].name</c>. Set on validation errors; an empty or missing value means the
    /// error is not about one field.
    /// </summary>
    public const string Field = "field";
}
