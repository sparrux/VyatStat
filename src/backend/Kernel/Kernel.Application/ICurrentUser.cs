namespace VyatStat.Kernel.Application;

/// <summary>The user who sent the current request, for command and query handlers (ADR-012).</summary>
public interface ICurrentUser
{
    /// <summary>The id of the signed-in user.</summary>
    /// <exception cref="InvalidOperationException">
    /// The request is anonymous: the endpoint allows it, or the code runs outside a request.
    /// </exception>
    Guid Id { get; }
}
