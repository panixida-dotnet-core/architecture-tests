using Humanizer;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Aggregates;

internal sealed record ReadPersistence(Type Aggregate, Type? Contract, Type? Model, Type? Repository,
    string ContractName, string ModelName, string RepositoryName)
{
    private const string ReadContextSuffix = "ReadDbContext";
    private const string ContextNamespace = "Persistence.Core";
    private const string FeatureNamespace = "Persistence.Features";
    private const string RepositorySuffix = "ReadRepository";
    private const string ModelSuffix = "ReadDbModel";

    internal static string ContextName(PersistenceModule module)
    {
        return $"{module.Infrastructure.GetName().Name}.{ContextNamespace}.{module.ShortName}{ReadContextSuffix}";
    }

    internal static ReadPersistence Find(PersistenceModule module, Type aggregate)
    {
        var feature = aggregate.Name.Pluralize(inputIsKnownToBeSingular: true);
        var contract = $"{module.Application.GetName().Name}.{feature}.Abstractions.I{feature}{RepositorySuffix}";
        var read = $"{module.Infrastructure.GetName().Name}.{FeatureNamespace}.{feature}.Read";
        var model = $"{read}.DbModels.{aggregate.Name}{ModelSuffix}";
        var repository = $"{read}.{feature}{RepositorySuffix}";
        return new ReadPersistence(aggregate, module.Application.GetType(contract), module.Infrastructure.GetType(model),
            module.Infrastructure.GetType(repository), contract, model, repository);
    }
}
