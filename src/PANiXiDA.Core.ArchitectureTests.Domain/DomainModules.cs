using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Domain.Discovery;
using PANiXiDA.Core.ArchitectureTests.Domain.Validation;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Domain;

/// <summary>Shares module discovery between domain assembly and test source conventions.</summary>
public sealed class DomainModules
{
    private readonly ProjectCatalog _catalog;
    private readonly string _repository;

    private DomainModules(ProjectCatalog catalog, string repository)
    {
        _catalog = catalog;
        _repository = repository;
    }

    /// <summary>Discovers production projects independently of the presence of unit test sources.</summary>
    public static DomainModules Discover(string testDirectory, string root = "", string profile = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(testDirectory);
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(profile);
        var source = Repository.FindSource(Path.GetFullPath(testDirectory), root);
        var catalog = new ProjectCatalog(Repository.Discover(source), ArchitectureProfile.Select(source, profile));
        return new DomainModules(catalog, Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(source))!);
    }

    /// <summary>Reads one snapshot of the expected unit test files for complete modules.</summary>
    public DomainSuite ReadTests()
    {
        var files = new Lazy<HashSet<string>>(() => TestSources.Files(_repository));
        return new DomainSuite([.. DomainTypes.Discover(_catalog).Select(type => DomainTest.Read(type, _repository, files.Value))]);
    }

    /// <summary>Checks local identifier types and external owner names across all Domain assemblies.</summary>
    public void ValidateIdentifierOwners()
    {
        var types = _catalog.ModuleProjects.Where(project => project.Layer == Layer.Domain).SelectMany(DomainTypes.Load);
        var missing = IdentifierOwners.Missing([.. types]);
        if (missing.Length > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, missing));
        }
    }
}
