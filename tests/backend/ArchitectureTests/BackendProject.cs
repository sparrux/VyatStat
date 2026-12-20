using System.Xml.Linq;

namespace VyatStat.ArchitectureTests;

/// <summary>The layers of the Kernel and of a module, named by the project suffix.</summary>
enum Layer
{
    Domain,
    Application,
    Infrastructure,
    Api,
    Contracts,
}

/// <summary>A backend project from <c>src/backend</c>, read from its <c>.csproj</c> file.</summary>
sealed record BackendProject(
    string Name,
    string FolderName,
    string? AssemblyName,
    string? RootNamespace,
    IReadOnlyList<string> ProjectReferences)
{
    public const string KernelName = "Kernel";
    public const string HostName = "Api";
    public const string AppHostName = "AppHost";
    public const string ServiceDefaultsName = "ServiceDefaults";

    static readonly string[] _hostProjects = [HostName, AppHostName, ServiceDefaultsName];

    static readonly Lazy<List<BackendProject>> _allProjects = new(Load);

    public static IReadOnlyList<BackendProject> All => _allProjects.Value;

    public static IEnumerable<BackendProject> Modules => All.Where(project => project.Module is not null and not KernelName);

    public static IEnumerable<string> ModuleNames => Modules.Select(project => project.Module!).Distinct();

    /// <summary><c>Kernel</c> or a module name; <see langword="null"/> for the host projects and names of another shape.</summary>
    public string? Module => SplitName()?.Module;

    /// <summary>The layer from the project name suffix; <see langword="null"/> for the host projects and unknown suffixes.</summary>
    public Layer? Layer => SplitName()?.Layer;

    public bool IsHostProject => _hostProjects.Contains(Name);

    public bool IsKernel => Module == KernelName;

    public static BackendProject Get(string name) => All.Single(project => project.Name == name);

    public static BackendProject? Find(string module, Layer layer) =>
        All.SingleOrDefault(project => project.Module == module && project.Layer == layer);

    public override string ToString() => Name;

    (string Module, Layer Layer)? SplitName()
    {
        var separator = Name.LastIndexOf('.');
        if (separator <= 0 || IsHostProject)
        {
            return null;
        }

        var module = Name[..separator];
        var suffix = Name[(separator + 1)..];
        var layer = Enum.GetValues<Layer>().Cast<Layer?>().FirstOrDefault(layer => layer.ToString() == suffix);

        return !module.Contains('.') && layer is { } known ? (module, known) : null;
    }

    static List<BackendProject> Load()
    {
        var backend = Path.Combine(RepositoryRoot(), "src", "backend");

        return Directory.EnumerateFiles(backend, "*.csproj", SearchOption.AllDirectories)
            .Where(path => !IsBuildOutput(path))
            .Select(Read)
            .OrderBy(project => project.Name, StringComparer.Ordinal)
            .ToList();
    }

    static BackendProject Read(string path)
    {
        var document = XDocument.Load(path);
        var properties = document.Descendants("PropertyGroup").Elements().ToList();
        var references = document.Descendants("ProjectReference")
            .Select(reference => Path.GetFileNameWithoutExtension(reference.Attribute("Include")!.Value.Replace('\\', '/')))
            .Order(StringComparer.Ordinal)
            .ToList();

        return new BackendProject(
            Name: Path.GetFileNameWithoutExtension(path),
            FolderName: Path.GetFileName(Path.GetDirectoryName(path)!),
            AssemblyName: properties.LastOrDefault(property => property.Name == "AssemblyName")?.Value,
            RootNamespace: properties.LastOrDefault(property => property.Name == "RootNamespace")?.Value,
            ProjectReferences: references);
    }

    static bool IsBuildOutput(string path) =>
        path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) is var parts
        && (parts.Contains("bin") || parts.Contains("obj"));

    static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "VyatStat.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException($"VyatStat.slnx is not found above {AppContext.BaseDirectory}.");
    }
}
