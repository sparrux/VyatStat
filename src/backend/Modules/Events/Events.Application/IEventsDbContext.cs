using Microsoft.EntityFrameworkCore;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application.Persistence;

namespace VyatStat.Events.Application;

/// <summary>
/// The database of the module for its handlers (ADR-027). It has aggregate roots only: members and roles are read and
/// changed through <see cref="Event"/>.
/// </summary>
interface IEventsDbContext : IUnitOfWork
{
    DbSet<Event> Events { get; }
}
