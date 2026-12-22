using Microsoft.EntityFrameworkCore;
using VyatStat.Identity.Domain.Invites;
using VyatStat.Kernel.Application.Persistence;

namespace VyatStat.Identity.Application;

/// <summary>
/// The database of the module for its handlers (ADR-027). Users are not here: ASP.NET Core Identity stores them behind
/// <c>IUserAccounts</c> and <c>IUserSessions</c> (ADR-024).
/// </summary>
interface IIdentityDbContext : IUnitOfWork
{
    /// <summary>At most one row: the first generated code creates it and later ones change it.</summary>
    DbSet<RegistrationInvite> RegistrationInvites { get; }
}
