using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Validation;

internal sealed class ProjectReferenceRules(ProjectCatalog catalog)
{
    internal void CheckModuleReferences()
    {
        var common = catalog.Profile.RequiresCommon ? catalog.Common.Name : null;
        Check(catalog.ModuleProjects, (source, target) => DependencyPolicy.Allows(source, target, common));
    }

    internal void CheckContractsConsumers()
    {
        var contracts = Contracts().Select(project => project.Name).ToHashSet(StringComparer.Ordinal);
        Check(catalog.Projects.Values, (source, target) =>
            DependencyPolicy.CanUseContracts(source.Layer) || !contracts.Contains(target));
    }

    internal void CheckContracts()
    {
        Check(Contracts(), (_, _) => false);
    }

    internal void CheckCommon()
    {
        Check([catalog.Common], (_, _) => false);
    }

    private IEnumerable<ProductionProject> Contracts()
    {
        return catalog.Modules.Select(module => catalog.Require($"{module}.{Layer.Contracts}"));
    }

    private static void Check(IEnumerable<ProductionProject> projects, Func<ProductionProject, string, bool> allowed)
    {
        var violations = projects.SelectMany(source => source.References
            .Where(target => !allowed(source, target))
            .Select(target => $"{source.Name} must not reference {target}."))
            .Order(StringComparer.Ordinal)
            .ToArray();
        if (violations.Length > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, violations));
        }
    }
}
