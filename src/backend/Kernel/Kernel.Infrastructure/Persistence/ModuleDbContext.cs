using Microsoft.EntityFrameworkCore;

namespace VyatStat.Kernel.Infrastructure.Persistence;

/// <summary>
/// Base <see cref="DbContext"/> of a module: the module's tables live in its own PostgreSQL schema.
/// </summary>
/// <remarks>
/// <para>
/// The model is built in this order: the default schema <see cref="Schema"/>, every
/// <see cref="IEntityTypeConfiguration{TEntity}"/> in the assembly of the derived context, <see cref="ConfigureModel"/>
/// and then the Kernel conventions (<see cref="ModelBuilderExtensions.ApplyKernelConventions"/>). The migrations
/// history table is in the module schema too.
/// </para>
/// <para>
/// Register the context with <see cref="HostApplicationBuilderExtensions.AddModuleDbContext{TContext}"/>: it adds the
/// interceptors that dispatch domain events and turn deletes into soft deletes. A context that cannot derive from this
/// type (Identity derives from <c>IdentityDbContext</c>) sets the default schema and calls
/// <see cref="ModelBuilderExtensions.ApplyKernelConventions"/> itself.
/// </para>
/// </remarks>
/// <param name="options">The options of the derived context.</param>
public abstract class ModuleDbContext(DbContextOptions options) : DbContext(options)
{
    /// <summary>
    /// The PostgreSQL schema of the module, in snake_case: <c>events</c>, <c>identity</c>.
    /// </summary>
    protected abstract string Schema { get; }

    /// <inheritdoc />
    protected sealed override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);

        ConfigureModel(modelBuilder);

        modelBuilder.ApplyKernelConventions();
    }

    /// <summary>
    /// Configures what the entity type configurations of the module do not, such as sequences or functions.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    protected virtual void ConfigureModel(ModelBuilder modelBuilder)
    {
    }
}
