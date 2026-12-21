using ArchUnitNET.Fluent;
using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static VyatStat.ArchitectureTests.BackendArchitecture;
using static VyatStat.ArchitectureTests.BackendProject;

namespace VyatStat.ArchitectureTests;

/// <summary>
/// Type dependencies between the Kernel, the modules and their layers. Module rules run for every module the host
/// references, so a new module is checked without changes here. Rules: docs/ru/development/repository-structure.md.
/// </summary>
public sealed class DependencyRuleTests
{
    // A lower layer must not see the layers above it: Api → Application → Domain, Infrastructure → Application, Domain.
    static readonly Dictionary<Layer, Layer[]> _forbiddenLayers = new()
    {
        [Layer.Domain] = [Layer.Application, Layer.Infrastructure, Layer.Api],
        [Layer.Application] = [Layer.Infrastructure, Layer.Api],
        [Layer.Infrastructure] = [Layer.Api],
        [Layer.Api] = [Layer.Infrastructure],
        [Layer.Contracts] = [Layer.Domain, Layer.Application, Layer.Infrastructure, Layer.Api],
    };

    public static TheoryData<string> KernelAndModules => [KernelName, .. ModuleNames];

    [Theory]
    [MemberData(nameof(KernelAndModules))]
    public void KernelOrModule_CheckingLayerDependencies_NoLayerDependsOnHigherLayer(string module)
    {
        // Given
        var rules =
            from pair in _forbiddenLayers
            let lower = Find(module, pair.Key)
            where lower is not null
            let higher = pair.Value.Select(layer => Find(module, layer)).OfType<BackendProject>().ToList()
            where higher.Count > 0
            select Types().That().Are(TypesOf(lower)).Should().NotDependOnAny(TypesOf(higher));

        // When, Then
        CheckAll(rules);
    }

    [Fact]
    public void Kernel_CheckingDependencies_DependsOnNoModuleOrHostProject()
    {
        // Given
        var kernel = CheckedProjects.Where(project => project.IsKernel).ToList();
        var others = CheckedProjects.Where(project => !project.IsKernel).ToList();

        // When
        var rule = Types().That().Are(TypesOf(kernel)).Should().NotDependOnAny(TypesOf(others));

        // Then
        rule.Check(Architecture);
    }

    [Fact]
    public void BackendProject_CheckingDependencies_NothingDependsOnHost()
    {
        // Given
        var host = Get(HostName);
        var others = CheckedProjects.Where(project => project != host).ToList();

        // When
        var rule = Types().That().Are(TypesOf(others)).Should().NotDependOnAny(TypesOf(host));

        // Then
        rule.Check(Architecture);
    }

    // Passes while there are no modules, and checks every module once there are.
    [Fact]
    public void Module_CheckingDependencies_ReachesOtherModulesOnlyThroughContracts()
    {
        // Given
        var rules =
            from module in ModuleNames
            let own = Modules.Where(project => project.Module == module).ToList()
            let otherInternals = Modules.Where(project => project.Module != module && project.Layer != Layer.Contracts).ToList()
            where otherInternals.Count > 0
            select Types().That().Are(TypesOf(own)).Should().NotDependOnAny(TypesOf(otherInternals));

        // When, Then
        CheckAll(rules);
    }

    // Passes while there are no modules, and checks every module once there are.
    [Fact]
    public void ModuleContracts_CheckingDependencies_DependOnlyOnKernel()
    {
        // Given
        var rules =
            from contracts in Modules.Where(project => project.Layer == Layer.Contracts)
            let others = CheckedProjects.Where(project => !project.IsKernel && project != contracts).ToList()
            select Types().That().Are(TypesOf(contracts)).Should().NotDependOnAny(TypesOf(others));

        // When, Then
        CheckAll(rules);
    }

    [Fact]
    public void DomainApplicationOrContracts_CheckingDependencies_DoesNotDependOnAspNetCore()
    {
        // Given
        var projects = CheckedProjects
            .Where(project => project.Layer is Layer.Domain or Layer.Application or Layer.Contracts)
            .ToList();

        // When
        var rule = Types().That().Are(TypesOf(projects)).Should()
            .NotDependOnAnyTypesThat().ResideInNamespaceOrBelow(AspNetCoreNamespace)
            .Because("only Kernel.Api, the module Api projects and the host work with HTTP");

        // Then
        rule.Check(Architecture);
    }

    // ASP.NET Core Identity keeps its types in Microsoft.AspNetCore.Identity, but its stores have nothing to do with
    // HTTP: the Identity module keeps its users in Infrastructure (ADR-024). So do the Data Protection keys (ADR-021).
    [Fact]
    public void Infrastructure_CheckingDependencies_DependsOnAspNetCoreOnlyForIdentityAndDataProtection()
    {
        // Given
        var projects = CheckedProjects.Where(project => project.Layer == Layer.Infrastructure).ToList();

        // When
        var rule = Types().That().Are(TypesOf(projects)).Should()
            .NotDependOnAnyTypesThat().ResideInNamespaceMatching(AspNetCoreExceptStoresPattern)
            .Because("Infrastructure works with HTTP only through ASP.NET Core Identity, and stores the Data Protection keys");

        // Then
        rule.Check(Architecture);
    }

    [Fact]
    public void DomainOrContracts_CheckingDependencies_DoesNotDependOnEntityFrameworkCore()
    {
        // Given
        var projects = CheckedProjects
            .Where(project => project.Layer is Layer.Domain or Layer.Contracts)
            .ToList();

        // When
        var rule = Types().That().Are(TypesOf(projects)).Should()
            .NotDependOnAnyTypesThat().ResideInNamespaceOrBelow("Microsoft.EntityFrameworkCore")
            .Because("persistence belongs to Infrastructure");

        // Then
        rule.Check(Architecture);
    }

    const string AspNetCoreNamespace = "Microsoft.AspNetCore";
    // Microsoft.AspNetCore and every namespace below it, except Identity and DataProtection and below.
    const string AspNetCoreExceptStoresPattern = @"^Microsoft\.AspNetCore(?!\.(Identity|DataProtection)(\.|$))(\..+)?$";

    static void CheckAll(IEnumerable<IArchRule> rules)
    {
        var list = rules.ToList();
        if (list.Count > 0)
        {
            list.Aggregate((combined, rule) => combined.And(rule)).Check(Architecture);
        }
    }
}
