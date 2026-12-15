using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Discovery;

internal sealed class ProjectCatalog
{
    internal ProjectCatalog(ProductionProject[] projects, ArchitectureProfile profile)
    {
        Profile = profile;
        Projects = projects.ToDictionary(project => project.Name, StringComparer.Ordinal);
        Modules = [.. projects.Where(project => profile.RequiredLayers.Contains(project.Layer))
            .Select(project => project.Prefix)
            .Distinct(StringComparer.Ordinal)];
        if (Modules.Length == 0)
        {
            throw new InvalidOperationException($"No modules discovered in production projects under {ArchitectureProfile.SourceDirectory}.");
        }
    }

    internal ArchitectureProfile Profile { get; }

    internal Dictionary<string, ProductionProject> Projects { get; }

    internal string[] Modules { get; }

    internal ProductionProject Host => SingleProject(Profile.HostLayer);

    internal ProductionProject Common => Require($"{Host.Prefix}.{Profile.SharedLayer}");

    internal IEnumerable<ProductionProject> ModuleProjects =>
        Projects.Values.Where(project => Profile.RequiredLayers.Contains(project.Layer));

    internal bool IsComplete(string module)
    {
        return Profile.RequiredLayers.All(layer => Projects.ContainsKey($"{module}.{layer}"));
    }

    internal IEnumerable<ProductionProject> ArchitecturalProjects()
    {
        yield return Host;
        if (Profile.RequiresCommon)
        {
            yield return Common;
        }

        foreach (var module in Modules)
        {
            foreach (var layer in Profile.RequiredLayers)
            {
                yield return Require($"{module}.{layer}");
            }
        }
    }

    private ProductionProject SingleProject(Layer layer)
    {
        var candidates = Projects.Values.Where(project => project.Layer == layer).ToArray();
        return candidates.Length == 1
            ? candidates[0]
            : throw new InvalidOperationException($"Expected one {layer} project, found {candidates.Length}.");
    }

    internal ProductionProject Require(string name)
    {
        return Projects.TryGetValue(name, out var project)
            ? project
            : throw new InvalidOperationException($"Missing required production project '{name}'.");
    }
}
