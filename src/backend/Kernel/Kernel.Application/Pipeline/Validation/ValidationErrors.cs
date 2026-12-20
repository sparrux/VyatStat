using System.Text.Json;
using ErrorOr;
using FluentValidation;
using FluentValidation.Results;

namespace VyatStat.Kernel.Application.Pipeline.Validation;

// Runs FluentValidation validators and turns their failures into ErrorOr validation errors.
static class ValidationErrors
{
    // Placeholders that describe the property itself: the value may be a password or an invite code, its length
    // (TotalLength) tells how long the password is, and the name is already in the field path.
    static readonly HashSet<string> _excludedPlaceholders =
        ["PropertyName", "PropertyValue", "PropertyPath", "TotalLength"];

    public static async Task<List<Error>> ValidateAsync<TRequest>(
        TRequest request,
        IEnumerable<IValidator<TRequest>> validators,
        CancellationToken cancellationToken)
    {
        var errors = new List<Error>();

        // Validators run one after another: an async rule may use the scoped DbContext, which is not thread-safe.
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, cancellationToken);
            errors.AddRange(result.Errors.Select(ToError));
        }

        return errors;
    }

    public static Error ToError(ValidationFailure failure)
    {
        var metadata = new Dictionary<string, object>
        {
            [ErrorMetadataKeys.Field] = ToFieldPath(failure.PropertyName),
        };

        foreach (var (name, value) in failure.FormattedMessagePlaceholderValues ?? [])
        {
            if (!_excludedPlaceholders.Contains(name) && value is not null)
            {
                metadata[JsonNamingPolicy.CamelCase.ConvertName(name)] = value;
            }
        }

        return Error.Validation(code: failure.ErrorCode, description: failure.ErrorMessage, metadata: metadata);
    }

    // "Schedule.EndsAt" -> "schedule.endsAt", "Roles[0].Name" -> "roles[0].name".
    public static string ToFieldPath(string? propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
        {
            return string.Empty;
        }

        var segments = propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName);

        return string.Join('.', segments);
    }
}
