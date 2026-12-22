using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace VyatStat.Kernel.Api.Requests;

/// <summary>
/// An enum in the query string, written like in JSON: the camelCase name (API conventions).
/// </summary>
/// <remarks>
/// Minimal API itself reads only the C# name or a number: <c>?status=pending</c> would be a <c>400</c>. Declare the
/// parameter as <c>EnumParameter&lt;RegistrationStatus&gt;? status = null</c>; the OpenAPI document lists the names.
/// </remarks>
/// <typeparam name="TEnum">The enum type.</typeparam>
/// <param name="Value">The value.</param>
public readonly record struct EnumParameter<TEnum>(TEnum Value)
    where TEnum : struct, Enum
{
    /// <summary>Reads a value; Minimal API finds this method by its signature.</summary>
    /// <param name="text">The text from the query string.</param>
    /// <param name="result">The value, if the text is the name of one.</param>
    /// <returns>Whether the text is a camelCase name of the enum.</returns>
    [SuppressMessage(
        "Design",
        "CA1000:Do not declare static members on generic types",
        Justification = "Minimal API looks for the method on the type itself.")]
    public static bool TryParse(string? text, out EnumParameter<TEnum> result)
    {
        foreach (var value in Enum.GetValues<TEnum>())
        {
            if (JsonNamingPolicy.CamelCase.ConvertName(value.ToString()) == text)
            {
                result = new EnumParameter<TEnum>(value);
                return true;
            }
        }

        result = default;
        return false;
    }
}
