using static VyatStat.ArchitectureTests.BackendProject;

namespace VyatStat.ArchitectureTests;

/// <summary>
/// Project names and project references, read from the <c>.csproj</c> files: the compiler drops a reference
/// that no code uses, so type rules alone do not see it. Rules: docs/ru/development/repository-structure.md.
/// </summary>
public sealed class ProjectStructureTests
{
    public static TheoryData<string> Projects => [.. All.Select(project => project.Name)];

    public static TheoryData<string> CheckedProjects => [.. BackendArchitecture.CheckedProjects.Select(project => project.Name)];

    [Theory]
    [MemberData(nameof(Projects))]
    public void BackendProject_ReadingName_IsHostKernelOrModuleLayer(string name)
    {
        // Given
        var project = Get(name);

        // When
        var known = project.IsHostProject || project.Layer is not null;

        // Then
        known.ShouldBeTrue(
            $"{name}: a backend project is Api, AppHost, ServiceDefaults or <Module>.<Layer>, "
            + $"where the layer is one of {string.Join(", ", Enum.GetNames<Layer>())}.");
        (project.IsKernel && project.Layer == Layer.Contracts).ShouldBeFalse("Kernel has no Contracts project.");
    }

    [Theory]
    [MemberData(nameof(Projects))]
    public void BackendProject_ComparingFolderAndAssemblyName_BothMatchProjectName(string name)
    {
        // Given
        var project = Get(name);

        // When
        var assemblyName = project.AssemblyName ?? name;

        // Then
        project.FolderName.ShouldBe(name);
        assemblyName.ShouldBe(name);
    }

    [Theory]
    [MemberData(nameof(Projects))]
    public void BackendProject_ReadingRootNamespace_IsProjectNameWithVyatStatPrefix(string name)
    {
        // Given
        var project = Get(name);

        // When
        var rootNamespace = project.RootNamespace;

        // Then
        rootNamespace.ShouldBe($"VyatStat.{name}");
    }

    [Theory]
    [MemberData(nameof(Projects))]
    public void BackendProject_ReadingProjectReferences_ReferencesOnlyAllowedProjects(string name)
    {
        // Given
        var project = Get(name);
        var allowed = AllowedReferences(project);

        // When
        var forbidden = project.ProjectReferences.Except(allowed).ToList();

        // Then
        forbidden.ShouldBeEmpty(
            $"{name} may reference only: {(allowed.Count == 0 ? "nothing" : string.Join(", ", allowed.Order()))}.");
    }

    [Theory]
    [MemberData(nameof(CheckedProjects))]
    public void BackendProject_LoadingAssembly_AssemblyIsInTestOutput(string name)
    {
        // Given
        var project = Get(name);

        // When
        var assembly = BackendArchitecture.FindAssembly(project);

        // Then
        assembly.ShouldNotBeNull($"{name} is referenced neither by the Api host nor by ArchitectureTests, so no rule checks it.");
    }

    /// <summary>
    /// Inside the Kernel and a module: <c>Api → Application → Domain</c>, <c>Infrastructure → Application, Domain</c>.
    /// A module layer may reference the same or lower Kernel layer; Application and Infrastructure may reference
    /// <c>*.Contracts</c> of any module; <c>Contracts</c> references only the Kernel. The host references the Api and
    /// Infrastructure of every module.
    /// </summary>
    static HashSet<string> AllowedReferences(BackendProject project)
    {
        if (project.IsHostProject)
        {
            return project.Name != HostName
                ? []
                :
                [
                    ServiceDefaultsName,
                    .. KernelProjects(Layer.Api, Layer.Infrastructure, Layer.Application, Layer.Domain),
                    .. Modules.Where(module => module.Layer is Layer.Api or Layer.Infrastructure).Select(module => module.Name),
                ];
        }

        if (project is not { Module: { } module, Layer: { } layer })
        {
            return [];
        }

        var sameModule = layer switch
        {
            Layer.Domain => [],
            Layer.Application => [Layer.Domain, Layer.Contracts],
            Layer.Infrastructure => [Layer.Application, Layer.Domain, Layer.Contracts],
            Layer.Api => [Layer.Application],
            Layer.Contracts => Array.Empty<Layer>(),
            _ => throw new ArgumentOutOfRangeException(nameof(project), layer, null),
        };

        HashSet<string> allowed = [.. sameModule.Select(lower => $"{module}.{lower}")];
        if (project.IsKernel)
        {
            return allowed;
        }

        allowed.UnionWith(layer switch
        {
            Layer.Domain => KernelProjects(Layer.Domain),
            Layer.Application => KernelProjects(Layer.Application, Layer.Domain),
            Layer.Infrastructure => KernelProjects(Layer.Infrastructure, Layer.Application, Layer.Domain),
            Layer.Api => KernelProjects(Layer.Api, Layer.Application, Layer.Domain),
            Layer.Contracts => KernelProjects(Layer.Application, Layer.Domain),
            _ => [],
        });

        if (layer is Layer.Application or Layer.Infrastructure)
        {
            allowed.UnionWith(Modules.Where(other => other.Layer == Layer.Contracts).Select(other => other.Name));
        }

        return allowed;
    }

    static IEnumerable<string> KernelProjects(params Layer[] layers) =>
        layers.Select(layer => $"{KernelName}.{layer}");
}
