namespace VyatStat.Kernel.Infrastructure.Persistence;

/// <summary>
/// A module context: names the PostgreSQL schema of the module.
/// </summary>
/// <remarks>
/// <see cref="HostApplicationBuilderExtensions.AddModuleDbContext{TContext}"/> reads <see cref="Schema"/> to put the
/// migrations history table in it; the context sets it as the default schema of its model.
/// </remarks>
public interface IModuleDbContext
{
    /// <summary>
    /// The PostgreSQL schema of the module, in snake_case: <c>events</c>, <c>identity</c>.
    /// </summary>
    static abstract string Schema { get; }
}
