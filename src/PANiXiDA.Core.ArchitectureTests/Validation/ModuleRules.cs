using System.Reflection;
using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Validation;

internal sealed class ModuleRules(ProjectCatalog catalog, Lazy<Dictionary<string, Assembly>> assemblies)
{
    private const string ConfigurationSuffix = "ModuleConfiguration";
    private const string SourceExtension = ".cs";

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
            foreach (var reference in assemblies.Value[source.Name].GetReferencedAssemblies())
            {
                if (internals.TryGetValue(reference.Name!, out var target) && target.Prefix != source.Prefix)
                {
                    throw new InvalidOperationException($"{source.Name} must not depend on {target.Name}.");
                }
            }
        }
    }

    internal void CheckConfigurations()
    {
        var host = catalog.Host;
        var configurationNamespace = catalog.Profile.ConfigurationNamespace!;
        var directory = Path.Combine(host.Directory, configurationNamespace.Replace('.', Path.DirectorySeparatorChar));
        foreach (var module in catalog.Modules)
        {
            var name = module[(module.LastIndexOf('.') + 1)..] + ConfigurationSuffix;
            var type = $"{host.Name}.{configurationNamespace}.{name}";
            if (assemblies.Value[host.Name].GetType(type) == null)
            {
                throw new InvalidOperationException($"Module '{module}' must declare '{type}'.");
            }

            var path = Path.Combine(directory, name + SourceExtension);
            if (!File.Exists(path))
            {
                throw new InvalidOperationException($"Module '{module}' configuration must reside at '{path}'.");
            }
        }
    }
}
