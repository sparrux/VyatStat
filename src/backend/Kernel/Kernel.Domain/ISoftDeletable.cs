namespace VyatStat.Kernel.Domain;

/// <summary>
/// An entity that is deleted softly: deletion sets <see cref="DeletedAt"/> instead of removing the row (ADR-018).
/// </summary>
/// <remarks>
/// The entity sets <see cref="DeletedAt"/> in its own domain method, which checks the rules and gets the current time
/// as a parameter. The module <c>DbContext</c> finds these entities by this interface: it hides deleted rows with
/// the <c>SoftDelete</c> query filter and turns an accidental physical delete into a soft one.
/// </remarks>
public interface ISoftDeletable
{
    /// <summary>
    /// When the entity was deleted, in UTC; <see langword="null"/> while the entity is not deleted.
    /// </summary>
    DateTimeOffset? DeletedAt { get; }
}
