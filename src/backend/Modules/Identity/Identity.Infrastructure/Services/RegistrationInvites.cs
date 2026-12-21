using Microsoft.EntityFrameworkCore;
using VyatStat.Identity.Application.Features.Invites.Abstractions;
using VyatStat.Identity.Domain.Invites;
using VyatStat.Identity.Infrastructure.Persistence;

namespace VyatStat.Identity.Infrastructure.Services;

sealed class RegistrationInvites(IdentityModuleDbContext context) : IRegistrationInvites
{
    // There is at most one row: the first command creates it and later ones change it.
    public Task<RegistrationInvite?> Find(CancellationToken cancellationToken) =>
        context.RegistrationInvites.SingleOrDefaultAsync(cancellationToken);

    public void Add(RegistrationInvite invite) => context.RegistrationInvites.Add(invite);

    public Task Save(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);
}
