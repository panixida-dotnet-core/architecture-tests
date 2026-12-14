using System.Reflection;
using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;
using PANiXiDA.Core.Domain.AggregateRoots;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;

internal sealed record PersistenceModule(string Name, Assembly Domain, Assembly Application, Assembly Infrastructure)
{
    internal string ShortName => Name[(Name.LastIndexOf('.') + 1)..];

    internal Type[] Aggregates => [.. Domain.GetTypes()
        .Where(type => type is { IsClass: true, IsAbstract: false } && typeof(IAggregateRoot).IsAssignableFrom(type))
        .OrderBy(type => type.FullName, StringComparer.Ordinal)];

    internal static PersistenceModule[] Discover(string testDirectory, string root, string profile)
    {
        var source = Repository.FindSource(Path.GetFullPath(testDirectory), root);
        var projects = new ProjectCatalog(Repository.Discover(source), ArchitectureProfile.Select(source, profile));
        return [.. projects.Modules.Select(name => new PersistenceModule(name,
            Load(name, Layer.Domain), Load(name, Layer.Application), Load(name, Layer.Infrastructure)))];

        Assembly Load(string module, Layer layer)
        {
            var project = projects.Require($"{module}.{layer}");
            return Assembly.Load(new AssemblyName(project.Name));
        }
    }
}
