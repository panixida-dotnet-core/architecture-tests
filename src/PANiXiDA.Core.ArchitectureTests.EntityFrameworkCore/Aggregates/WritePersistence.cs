using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Aggregates;

internal sealed record WritePersistence(Type Aggregate, Type[] Candidates, IServiceCollection Services,
    HashSet<string> Entities, Lazy<HashSet<string>> Inline, string? AlternateName)
{
    private const string RepositorySuffix = "Repository";
    private const string WriteNamespace = "Write";

    internal static IEnumerable<WritePersistence> Discover(PersistenceModule module, EntityFrameworkOptions options)
    {
        var services = options.CreateServices(module.Infrastructure, options.Configuration);
        var contexts = PersistenceTypes.Contexts(module).Where(PersistenceTypes.IsWriteContext).ToArray();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var entities = contexts.Select(type => (DbContext)scope.ServiceProvider.GetRequiredService(type))
            .SelectMany(context => context.Model.GetEntityTypes())
            .Select(entity => entity.ClrType.Name)
            .ToHashSet(StringComparer.Ordinal);
        var inline = new Lazy<HashSet<string>>(() => InlineConfigurations.Find(module.ProjectDirectory, contexts));
        var candidates = module.Infrastructure.GetTypes().Where(type => type is { IsClass: true, IsAbstract: false })
            .ToLookup(type => type.Namespace, StringComparer.Ordinal);
        foreach (var aggregate in module.Aggregates)
        {
            var feature = module.FeatureRoot(PersistenceModule.FeatureName(aggregate));
            yield return new WritePersistence(aggregate, [.. candidates[$"{feature}.{WriteNamespace}"]], services,
                entities, inline, options.AlternateInlineEntityName(aggregate));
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
        if (!Candidates.Any(IsConfiguration) && !ContainsEntity(Inline.Value))
        {
            yield return $"{Aggregate.FullName} must declare an EF configuration in its Write feature root or inline in a write context.";
        }

        if (!ContainsEntity(Entities))
        {
            yield return $"{Aggregate.FullName} must be mapped in a module write DbContext.";
        }
    }

    private bool IsConfiguration(Type type)
    {
        var contract = type.GetInterfaces().FirstOrDefault(candidate =>
            candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(IEntityTypeConfiguration<>));
        return contract?.GetGenericArguments()[0] == Aggregate;
    }

    private bool ContainsEntity(HashSet<string> names)
    {
        return names.Contains(Aggregate.Name) || (AlternateName is not null && names.Contains(AlternateName));
    }
}
