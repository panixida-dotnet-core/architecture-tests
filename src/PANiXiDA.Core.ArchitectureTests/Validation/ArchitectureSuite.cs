using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Validation;

/// <summary>Discovers production projects once and checks their architecture on demand.</summary>
public sealed class ArchitectureSuite
{
    private readonly ProjectCatalog _catalog;
    private readonly Dictionary<ArchitectureRule, Action> _checks;

    private ArchitectureSuite(ProjectCatalog catalog, string outputDirectory, string configuration)
    {
        _catalog = catalog;
        var assemblies = new Lazy<Dictionary<string, ProductionAssembly>>(new AssemblyCatalog(catalog, outputDirectory).Load);
        var layers = new LayerRules(catalog, assemblies);
        var references = new ProjectReferenceRules(catalog, configuration);
        var modules = new ModuleRules(catalog, assemblies);

        _checks = new Dictionary<ArchitectureRule, Action>
        {
            [ArchitectureRule.ModuleCompleteness] = modules.CheckCompleteness,
            [ArchitectureRule.ModuleApiImplementations] = () => ModuleApiRules.Check(catalog, outputDirectory),
            [ArchitectureRule.ModuleIsolation] = modules.CheckIsolation,
            [ArchitectureRule.HostConfigurations] = modules.CheckConfigurations,
            [ArchitectureRule.ContractsConsumers] = layers.CheckContractsConsumers,
            [ArchitectureRule.ContractsReferenceConsumers] = references.CheckContractsConsumers,
            [ArchitectureRule.ContractsReferences] = references.CheckContracts,
            [ArchitectureRule.CommonReferences] = references.CheckCommon,
            [ArchitectureRule.ModuleReferences] = references.CheckModuleReferences
        };
        foreach (var rule in DependencyPolicy.TypeRules.Keys)
        {
            _checks.Add(rule, () => layers.Check(rule));
        }
    }

    /// <summary>Locates the source tree above the test project or in an explicit repository root.</summary>
    /// <param name="testDirectory">Directory of the consuming test project.</param>
    /// <param name="outputDirectory">Directory containing the compiled production assemblies.</param>
    /// <param name="root">Optional repository path, relative to the test project or absolute.</param>
    /// <param name="profile">Modular, Template, or an empty string for automatic selection.</param>
    public static ArchitectureSuite Discover(string testDirectory, string outputDirectory, string root = "", string profile = "")
    {
        return Discover(testDirectory, outputDirectory, root, profile, string.Empty);
    }

    /// <summary>Discovers projects and evaluates required direct references in the specified build configuration.</summary>
    public static ArchitectureSuite Discover(string testDirectory, string outputDirectory, string root, string profile, string configuration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(testDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(configuration);
        var source = Repository.FindSource(Path.GetFullPath(testDirectory), root);
        var catalog = new ProjectCatalog(Repository.Discover(source), ArchitectureProfile.Select(source, profile));
        return new ArchitectureSuite(catalog, Path.GetFullPath(outputDirectory), configuration);
    }

    /// <summary>Checks one rule and throws on a violation. Returns false only for an inapplicable rule.</summary>
    public bool Validate(ArchitectureRule rule)
    {
        if (!_checks.TryGetValue(rule, out var check))
        {
            throw new ArgumentOutOfRangeException(nameof(rule));
        }

        if (!_catalog.Profile.AppliesTo(rule, _catalog.Modules.Length))
        {
            return false;
        }

        check();
        return true;
    }
}
