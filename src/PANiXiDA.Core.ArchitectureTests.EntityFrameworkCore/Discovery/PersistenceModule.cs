using System.Reflection;
using Humanizer;
using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;
using PANiXiDA.Core.Domain.AggregateRoots;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;

internal sealed record PersistenceModule(string Name, Assembly Domain, Assembly Application, Assembly Infrastructure)
{
    private const string FeatureNamespace = "Persistence.Features";

    internal static string FeatureName(Type aggregate) => aggregate.Name.Pluralize(inputIsKnownToBeSingular: true);

    internal string FeatureRoot(string feature) => $"{Infrastructure.GetName().Name}.{FeatureNamespace}.{feature}";

    internal bool IsComplete { get; init; } = true;

    internal string ProjectDirectory { get; init; } = string.Empty;

    internal string ShortName => Name[(Name.LastIndexOf('.') + 1)..];

    internal Type[] Aggregates => [.. Domain.GetTypes()
        .Where(type => type is { IsClass: true, IsAbstract: false } && typeof(IAggregateRoot).IsAssignableFrom(type))
        .OrderBy(type => type.FullName, StringComparer.Ordinal)];

    internal static PersistenceModule[] Discover(string testDirectory, string root, string profile)
    {
        return [.. RuntimeModule.Discover(testDirectory, root, profile).Select(module =>
            new PersistenceModule(module.Name, module.Load(Layer.Domain), module.Load(Layer.Application), module.Load(Layer.Infrastructure))
            {
                IsComplete = module.Projects.IsComplete(module.Name),
                ProjectDirectory = Path.GetDirectoryName(module.Project(Layer.Infrastructure).FilePath)!
            })];
    }
}
