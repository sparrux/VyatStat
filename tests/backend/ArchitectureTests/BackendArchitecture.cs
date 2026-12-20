using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Assembly = System.Reflection.Assembly;

namespace VyatStat.ArchitectureTests;

/// <summary>
/// The backend assemblies, loaded once for all rules. The test project references the host, and the host references
/// every module, so the assemblies of all backend projects but <c>AppHost</c> are in the output folder.
/// <see cref="ProjectStructureTests"/> fails if one is missing.
/// </summary>
static class BackendArchitecture
{
    static readonly Lazy<Dictionary<string, Assembly>> _loadedAssemblies = new(LoadAssemblies);

    static readonly Lazy<Architecture> _loadedArchitecture =
        new(() => new ArchLoader().LoadAssemblies([.. _loadedAssemblies.Value.Values]).Build());

    public static Architecture Architecture => _loadedArchitecture.Value;

    /// <summary>The projects whose code the rules check: every backend project but <c>AppHost</c>.</summary>
    public static IEnumerable<BackendProject> CheckedProjects =>
        BackendProject.All.Where(project => project.Name != BackendProject.AppHostName);

    public static Assembly? FindAssembly(BackendProject project) => _loadedAssemblies.Value.GetValueOrDefault(project.Name);

    public static Assembly AssemblyOf(BackendProject project) =>
        FindAssembly(project) ?? throw new InvalidOperationException($"The assembly of {project} is not loaded.");

    /// <summary>The types of the given projects, to use on either side of a rule.</summary>
    public static IObjectProvider<IType> TypesOf(IEnumerable<BackendProject> projects)
    {
        var assemblies = projects.Select(AssemblyOf).ToArray();

        return assemblies.Length == 0
            ? throw new ArgumentException("At least one project is required.", nameof(projects))
            : Types().That().ResideInAssembly(assemblies[0], assemblies[1..]).As(string.Join(", ", projects));
    }

    public static IObjectProvider<IType> TypesOf(params BackendProject[] projects) =>
        TypesOf(projects.AsEnumerable());

    static Dictionary<string, Assembly> LoadAssemblies()
    {
        var assemblies = new Dictionary<string, Assembly>();
        foreach (var project in CheckedProjects)
        {
            var path = Path.Combine(AppContext.BaseDirectory, project.Name + ".dll");
            if (File.Exists(path))
            {
                assemblies[project.Name] = Assembly.LoadFrom(path);
            }
        }

        return assemblies;
    }
}
