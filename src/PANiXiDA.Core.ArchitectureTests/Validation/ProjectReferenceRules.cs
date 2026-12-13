using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Validation;

internal sealed class ProjectReferenceRules(ProjectCatalog catalog, string configuration)
{
    internal void CheckModuleReferences()
    {
        var common = catalog.Profile.RequiresCommon ? catalog.Common.Name : null;
        var forbidden = ForbiddenReferences(catalog.ModuleProjects, (source, target) => DependencyPolicy.Allows(source, target, common));
        Check(forbidden.Concat(catalog.ModuleProjects.SelectMany(MissingReferences)));
    }

    internal void CheckContractsConsumers()
    {
        var contracts = Contracts().Select(project => project.Name).ToHashSet(StringComparer.Ordinal);
        Check(ForbiddenReferences(catalog.Projects.Values, (source, target) =>
            DependencyPolicy.CanUseContracts(source.Layer) || !contracts.Contains(target)));
    }

    internal void CheckContracts()
    {
        Check(ForbiddenReferences(Contracts(), (_, _) => false));
    }

    internal void CheckCommon()
    {
        Check(ForbiddenReferences([catalog.Common], (_, _) => false));
    }

    private IEnumerable<ProductionProject> Contracts()
    {
        return catalog.Modules.Select(module => catalog.Require($"{module}.{Layer.Contracts}"));
    }

    private IEnumerable<string> MissingReferences(ProductionProject source)
    {
        var required = DependencyPolicy.RequiredTargets(source.Layer);
        if (required.Length == 0)
        {
            return [];
        }

        var paths = DirectProjectReferences.Read(source.FilePath, configuration);
        return required.Select(layer => catalog.Require($"{source.Prefix}.{layer}"))
            .Where(target => !target.IsListedIn(paths))
            .Select(target => $"{source.Name} must directly reference {target.Name}.");
    }

    private static IEnumerable<string> ForbiddenReferences(IEnumerable<ProductionProject> projects, Func<ProductionProject, string, bool> allowed)
    {
        return projects.SelectMany(source => source.References
            .Where(target => !allowed(source, target))
            .Select(target => $"{source.Name} must not reference {target}."));
    }

    private static void Check(IEnumerable<string> errors)
    {
        var violations = errors.Order(StringComparer.Ordinal).ToArray();
        if (violations.Length > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, violations));
        }
    }
}
