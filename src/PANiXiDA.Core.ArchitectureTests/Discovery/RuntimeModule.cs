using System.Reflection;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Discovery;

internal sealed record RuntimeModule(string Name, ProjectCatalog Projects)
{
    internal static RuntimeModule[] Discover(string testDirectory, string root, string profile)
    {
        var source = Repository.FindSource(Path.GetFullPath(testDirectory), root);
        var projects = new ProjectCatalog(Repository.Discover(source), ArchitectureProfile.Select(source, profile));
        return [.. projects.Modules.Select(name => new RuntimeModule(name, projects))];
    }

    internal ProductionProject Project(Layer layer) => Projects.Require($"{Name}.{layer}");

    internal Assembly Load(Layer layer) => Assembly.Load(new AssemblyName(Project(layer).Name));

    internal static IEnumerable<(Type Implementation, Type[] Contracts)> Implementations(
        Assembly infrastructure, params Assembly[] layers)
    {
        var contracts = layers.SelectMany(layer => layer.GetTypes()).Where(type => type.IsInterface).ToArray();
        foreach (var type in infrastructure.GetTypes().Where(type => type is { IsClass: true, IsAbstract: false }))
        {
            var implemented = contracts.Where(contract => contract.IsAssignableFrom(type)).ToArray();
            if (implemented.Length > 0)
            {
                yield return (type, implemented);
            }
        }
    }
}
