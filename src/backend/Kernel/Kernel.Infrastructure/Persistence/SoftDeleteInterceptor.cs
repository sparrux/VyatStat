using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using VyatStat.Kernel.Domain;

namespace VyatStat.Kernel.Infrastructure.Persistence;

// Safety net of ADR-018: a Remove() of an ISoftDeletable entity sets DeletedAt instead of deleting the row. Entities
// are deleted by domain methods; this only catches deletes that bypass them, including cascades and orphans.
sealed class SoftDeleteInterceptor(TimeProvider timeProvider) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        SoftDelete(eventData.Context);

        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        SoftDelete(eventData.Context);

        return ValueTask.FromResult(result);
    }

    void SoftDelete(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var deleted = context.ChangeTracker.Entries()
            .Where(entry => entry is { State: EntityState.Deleted, Entity: ISoftDeletable })
            .ToList();

        if (deleted.Count == 0)
        {
            return;
        }

        var now = timeProvider.GetUtcNow();

        foreach (var entry in deleted)
        {
            // Modified, not Unchanged: other changes made to the entity in this save are written too, not lost.
            // A time already set by a domain method is kept.
            entry.State = EntityState.Modified;

            var deletedAt = entry.Property(nameof(ISoftDeletable.DeletedAt));
            deletedAt.CurrentValue ??= now;
            deletedAt.IsModified = true;
        }

        KeepOwnedEntities(context, deleted);
    }

    // Owned entities are deleted together with their owner; they share its row or belong to it, so they stay too.
    // Owned entities removed on their own (an item of an owned collection) are still deleted.
    static void KeepOwnedEntities(DbContext context, List<EntityEntry> owners)
    {
        var kept = owners;

        while (kept.Count > 0)
        {
            var current = kept;

            kept = context.ChangeTracker.Entries()
                .Where(entry => entry.State == EntityState.Deleted && current.Any(owner => IsOwnedBy(entry, owner)))
                .ToList();

            foreach (var entry in kept)
            {
                entry.State = EntityState.Modified;
            }
        }
    }

    static bool IsOwnedBy(EntityEntry entry, EntityEntry owner)
    {
        var ownership = entry.Metadata.FindOwnership();

        if (ownership is null || !ownership.PrincipalEntityType.IsAssignableFrom(owner.Metadata))
        {
            return false;
        }

        return ownership.Properties
            .Zip(ownership.PrincipalKey.Properties)
            .All(pair => Equals(
                entry.Property(pair.First.Name).CurrentValue,
                owner.Property(pair.Second.Name).CurrentValue));
    }
}
