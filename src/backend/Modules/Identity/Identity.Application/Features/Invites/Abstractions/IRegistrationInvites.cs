using VyatStat.Identity.Domain.Invites;

namespace VyatStat.Identity.Application.Features.Invites.Abstractions;

/// <summary>Storage of the registration invite, implemented by the module's infrastructure.</summary>
interface IRegistrationInvites
{
    /// <summary>Loads the invite for a change, or returns <see langword="null"/> if no code has been generated yet.</summary>
    Task<RegistrationInvite?> Find(CancellationToken cancellationToken);

    /// <summary>Adds a new invite; it is stored by <see cref="Save"/>.</summary>
    void Add(RegistrationInvite invite);

    /// <summary>Saves the added or changed invite.</summary>
    Task Save(CancellationToken cancellationToken);
}
