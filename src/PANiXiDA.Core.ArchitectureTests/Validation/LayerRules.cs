using System.Text.RegularExpressions;
using ArchUnitNET.Fluent;
using ArchUnitNET.Fluent.Extensions;
using ArchUnitNET.Loader;
using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Architecture = ArchUnitNET.Domain.Architecture;

namespace PANiXiDA.Core.ArchitectureTests.Validation;

internal sealed class LayerRules(ProjectCatalog catalog, Lazy<Dictionary<string, System.Reflection.Assembly>> assemblies)
{
    private readonly Lazy<Architecture> _architecture = new(() => new ArchLoader()
        .LoadAssemblies([.. assemblies.Value.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Value)])
        .Build());

    internal void Check(ArchitectureRule rule)
    {
        var (source, forbidden) = DependencyPolicy.TypeRules[rule];
        foreach (var target in forbidden)
        {
            CheckDependency(source, target);
        }
    }

    internal void CheckContractsConsumers()
    {
        foreach (var source in DependencyPolicy.ForbiddenConsumers)
        {
            CheckDependency(source, Layer.Contracts);
        }
    }

    private void CheckDependency(Layer source, Layer target)
    {
        var sources = Types().That().ResideInAssemblyMatching(Pattern(source)).As($"{source} layer");
        var targets = Types().That().ResideInAssemblyMatching(Pattern(target)).As($"{target} layer");
        IArchRule dependencyRule = Types().That().Are(sources)
            .Should().NotDependOnAny(targets)
            .WithoutRequiringPositiveResults();

        var results = dependencyRule.Evaluate(_architecture.Value).ToArray();
        if (results.Any(result => !result.Passed) && HasAssemblyReference(source, target))
        {
            throw new InvalidOperationException($"{source} must not depend on {target}.{Environment.NewLine}{results.ToErrorMessage()}");
        }
    }

    private bool HasAssemblyReference(Layer source, Layer target)
    {
        return assemblies.Value
            .Where(pair => catalog.Projects[pair.Key].Layer == source)
            .SelectMany(pair => pair.Value.GetReferencedAssemblies())
            .Any(reference => assemblies.Value.ContainsKey(reference.Name!)
                && catalog.Projects[reference.Name!].Layer == target);
    }

    private string Pattern(Layer layer)
    {
        return layer == Layer.Common && catalog.Profile.RequiresCommon
            ? $"^{Regex.Escape(catalog.Common.Name)}(,.*)?$"
            : $@".*\.{layer}(,.*)?$";
    }
}
