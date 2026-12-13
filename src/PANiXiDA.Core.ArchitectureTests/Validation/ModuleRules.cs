using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Validation;

internal sealed class ModuleRules(ProjectCatalog catalog, Lazy<Dictionary<string, ProductionAssembly>> assemblies)
{
    internal void CheckCompleteness()
    {
        _ = assemblies.Value;
        var root = Directory.GetParent(catalog.Host.SourceRoot)!.FullName;
        var solution = SolutionProjects.Find(root);
        if (solution == null)
        {
            return;
        }

        var paths = SolutionProjects.Read(solution);
        foreach (var project in catalog.ModuleProjects)
        {
            if (!project.IsListedIn(paths))
            {
                throw new InvalidOperationException($"Required project '{project.FilePath}' is missing from solution '{solution}'.");
            }
        }
    }

    internal void CheckIsolation()
    {
        if (catalog.Modules.Length < catalog.Profile.MinimumModules)
        {
            throw new InvalidOperationException($"At least {catalog.Profile.MinimumModules} modules are required for isolation.");
        }

        var internals = catalog.ModuleProjects
            .Where(project => DependencyPolicy.InternalLayers.Contains(project.Layer))
            .ToDictionary(project => project.Name, StringComparer.Ordinal);
        foreach (var source in internals.Values)
        {
            foreach (var reference in assemblies.Value[source.Name].References)
            {
                if (internals.TryGetValue(reference, out var target) && target.Prefix != source.Prefix)
                {
                    throw new InvalidOperationException($"{source.Name} must not depend on {target.Name}.");
                }
            }
        }
    }

    internal void CheckConfigurations()
    {
        var host = catalog.Host;
        foreach (var module in catalog.Modules)
        {
            var (type, path) = catalog.Profile.ConfigurationFor(host, module);
            if (!assemblies.Value[host.Name].Types.Contains(type))
            {
                throw new InvalidOperationException($"Module '{module}' must declare '{type}'.");
            }

            if (!File.Exists(path))
            {
                throw new InvalidOperationException($"Module '{module}' configuration must reside at '{path}'.");
            }
        }
    }
}
