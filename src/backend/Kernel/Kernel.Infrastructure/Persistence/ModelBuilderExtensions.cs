using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using VyatStat.Kernel.Domain;

namespace VyatStat.Kernel.Infrastructure.Persistence;

/// <summary>
/// Kernel conventions for the EF Core model of a module.
/// </summary>
public static class ModelBuilderExtensions
{
    /// <summary>
    /// Applies the Kernel conventions to every entity type already in the model: ignores
    /// <see cref="AggregateRoot.DomainEvents"/> and adds the <see cref="QueryFilters.SoftDelete"/> filter to every
    /// <see cref="ISoftDeletable"/> entity.
    /// </summary>
    /// <remarks>
    /// Call it at the end of <c>OnModelCreating</c>, after the entity types are configured.
    /// <see cref="ModuleDbContext"/> does this itself.
    /// </remarks>
    /// <param name="modelBuilder">The model builder.</param>
    /// <returns>The same model builder.</returns>
    public static ModelBuilder ApplyKernelConventions(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes().ToList())
        {
            // Conventions go on the root of a hierarchy; owned types are configured through their owner, and shared-type
            // entities (many-to-many join tables) are neither aggregates nor soft-deletable.
            if (entityType.BaseType is not null || entityType.IsOwned() || entityType.HasSharedClrType)
            {
                continue;
            }

            var entity = modelBuilder.Entity(entityType.Name);

            if (typeof(AggregateRoot).IsAssignableFrom(entityType.ClrType))
            {
                entity.Ignore(nameof(AggregateRoot.DomainEvents));
            }

            if (typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
            {
                entity.HasQueryFilter(QueryFilters.SoftDelete, NotDeleted(entityType));
            }
        }

        return modelBuilder;
    }

    // entity => EF.Property<DateTimeOffset?>(entity, "DeletedAt") == null; EF.Property also works when the entity
    // implements DeletedAt explicitly.
    static LambdaExpression NotDeleted(IMutableEntityType entityType)
    {
        var entity = Expression.Parameter(entityType.ClrType, "entity");
        var deletedAt = Expression.Call(
            typeof(EF),
            nameof(EF.Property),
            [typeof(DateTimeOffset?)],
            entity,
            Expression.Constant(nameof(ISoftDeletable.DeletedAt)));

        return Expression.Lambda(
            Expression.Equal(deletedAt, Expression.Constant(null, typeof(DateTimeOffset?))),
            entity);
    }
}
