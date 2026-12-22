using ErrorOr;
using Microsoft.EntityFrameworkCore;
using VyatStat.Kernel.Application.Persistence;

namespace VyatStat.Kernel.Infrastructure.Persistence;

/// <summary>
/// Base <see cref="DbContext"/> of a module: the module's tables live in its own PostgreSQL schema.
/// </summary>
/// <remarks>
/// <para>
/// A derived context also implements <see cref="IModuleDbContext"/> and passes the same schema to this constructor:
/// <code>
/// sealed class EventsDbContext(DbContextOptions&lt;EventsDbContext&gt; options)
///     : ModuleDbContext(options, Schema), IModuleDbContext
/// {
///     public static string Schema => "events";
/// }
/// </code>
/// </para>
/// <para>
/// The model is built in this order: the default schema, every <see cref="IEntityTypeConfiguration{TEntity}"/> in the
/// assembly of the derived context, <see cref="ConfigureModel"/> and then the Kernel conventions
/// (<see cref="ModelBuilderExtensions.ApplyKernelConventions"/>).
/// </para>
/// <para>
/// Register the context with <see cref="HostApplicationBuilderExtensions.AddModuleDbContext{TContext}"/>: it adds the
/// interceptors that dispatch domain events and turn deletes into soft deletes. A context that cannot derive from this
/// type (Identity derives from <c>IdentityUserContext</c>) implements <see cref="IModuleDbContext"/> and
/// <see cref="IUnitOfWork"/>, sets the default schema and calls
/// <see cref="ModelBuilderExtensions.ApplyKernelConventions"/> itself.
/// </para>
/// </remarks>
/// <param name="options">The options of the derived context.</param>
/// <param name="schema">The schema of the module, <see cref="IModuleDbContext.Schema"/> of the derived context.</param>
public abstract class ModuleDbContext(DbContextOptions options, string schema) : DbContext(options), IUnitOfWork
{
    const int EnumMaxLength = 50;

    /// <inheritdoc />
    public Task<ErrorOr<Success>> Save(CancellationToken cancellationToken) =>
        this.SaveUnitOfWorkAsync(cancellationToken);

    /// <summary>
    /// Stores every enum as its name: readable in SQL, and the order of the values in the code does not matter.
    /// </summary>
    /// <param name="configurationBuilder">The convention builder.</param>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);

        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(EnumMaxLength);
    }

    /// <inheritdoc />
    protected sealed override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(schema);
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
