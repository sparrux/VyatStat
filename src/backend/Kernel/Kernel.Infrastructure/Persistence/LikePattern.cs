namespace VyatStat.Kernel.Infrastructure.Persistence;

/// <summary>
/// Patterns for <c>EF.Functions.ILike(column, pattern, LikePattern.Escape)</c>, the search ignoring letter case.
/// </summary>
public static class LikePattern
{
    /// <summary>The escape character of the patterns; pass it to <c>ILike</c>.</summary>
    public const string Escape = @"\";

    /// <summary>
    /// The pattern of the values that contain <paramref name="text"/>; <c>%</c> and <c>_</c> in it are plain characters.
    /// </summary>
    /// <param name="text">The text the user typed.</param>
    /// <returns>The pattern.</returns>
    public static string Contains(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var escaped = text
            .Replace(Escape, Escape + Escape, StringComparison.Ordinal)
            .Replace("%", Escape + "%", StringComparison.Ordinal)
            .Replace("_", Escape + "_", StringComparison.Ordinal);

        return $"%{escaped}%";
    }
}
