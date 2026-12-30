using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Aggregates;

internal sealed record WritePersistence(Type Aggregate, Type[] Candidates, IServiceCollection Services,
    HashSet<Type> Entities, Lazy<HashSet<string>> Inline, string? AlternateName)
{
    private const string RepositorySuffix = "Repository";
    private const string WriteNamespace = "Write";

    private IdentityMapping? Identity { get; init; }

    private string ProjectDirectory { get; init; } = string.Empty;

    internal static IEnumerable<WritePersistence> Discover(PersistenceModule module, EntityFrameworkOptions options)
    {
        var aggregates = module.Aggregates;
        if (aggregates.Length == 0)
        {
            yield break;
        }

        var services = options.CreateServices(module.Infrastructure, options.Configuration);
        var contexts = PersistenceTypes.Contexts(module).Where(PersistenceTypes.IsWriteContext).ToArray();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var models = contexts.ToDictionary(type => type, type =>
            ((DbContext)scope.ServiceProvider.GetRequiredService(type)).Model.GetEntityTypes()
                .Select(entity => entity.ClrType).ToHashSet());
        var entities = models.Values.SelectMany(types => types).ToHashSet();
        var inline = new Lazy<HashSet<string>>(() => InlineConfigurations.Find(module.ProjectDirectory, contexts));
        var candidates = module.Infrastructure.GetTypes().Where(type => type is { IsClass: true, IsAbstract: false })
            .ToLookup(type => type.Namespace, StringComparer.Ordinal);
        foreach (var aggregate in aggregates)
        {
            var writeRoot = $"{module.FeatureRoot(PersistenceModule.FeatureName(aggregate))}.{WriteNamespace}";
            var alternate = options.AlternateInlineEntityName(aggregate);
            var identity = alternate is null && !entities.Contains(aggregate)
                ? IdentityMapping.Find(module, aggregate, writeRoot, contexts)
                : null;
            yield return new WritePersistence(aggregate, [.. candidates[writeRoot]], services,
                identity is null ? entities : models[identity.Context], inline, alternate)
            {
                Identity = identity,
                ProjectDirectory = module.ProjectDirectory
            };
        }
    }

    internal IEnumerable<string> RepositoryViolations()
    {
        var repositories = Candidates.Where(type => type.Name.EndsWith(RepositorySuffix, StringComparison.Ordinal)).ToArray();
        if (repositories.Length != 1)
        {
            var names = string.Join(", ", repositories.Select(type => type.FullName).Order(StringComparer.Ordinal));
            yield return $"{Aggregate.FullName} requires exactly one repository in its Write feature root, found {repositories.Length} ({names}).";
        }
        else if (!Services.Any(entry => entry.ImplementationType == repositories[0] || entry.ServiceType == repositories[0]))
        {
            yield return $"{repositories[0].FullName} must be registered in module services.";
        }
    }

    internal IEnumerable<string> ConfigurationViolations()
    {
        if (!Candidates.Any(IsConfiguration) && !HasInlineMapping())
        {
            yield return $"{Aggregate.FullName} must declare an EF configuration in its Write feature root or inline in a write context.";
        }

        if (!Entities.Contains(Identity?.Entity ?? Aggregate) && !Entities.Any(entity => entity.Name == AlternateName))
        {
            yield return $"{Aggregate.FullName} must be mapped in a module write DbContext.";
        }
    }

    private bool IsConfiguration(Type type)
    {
        var contract = typeof(IEntityTypeConfiguration<>).MakeGenericType(Aggregate);
        return contract.IsAssignableFrom(type);
    }

    private bool HasInlineMapping()
    {
        return Identity is null
            ? Inline.Value.Contains(Aggregate.Name) || (AlternateName is not null && Inline.Value.Contains(AlternateName))
            : InlineConfigurations.DeclaresIdentity(ProjectDirectory, Identity);
    }
}
