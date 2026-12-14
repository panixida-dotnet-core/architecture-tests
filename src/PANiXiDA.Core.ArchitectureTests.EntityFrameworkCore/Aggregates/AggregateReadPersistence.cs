using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PANiXiDA.Core.Application.Persistence;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read.Models;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Aggregates;

internal static class AggregateReadPersistence
{
    internal static IEnumerable<string> Check(PersistenceModule module, EntityFrameworkOptions options)
    {
        var aggregates = module.Aggregates;
        if (aggregates.Length == 0)
        {
            yield break;
        }

        var name = ReadPersistence.ContextName(module);
        var type = module.Infrastructure.GetType(name);
        if (!PersistenceTypes.IsReadContext(type))
        {
            yield return $"{module.Name} has aggregates and must declare '{name}' in Persistence/Core.";
            yield break;
        }

        using var provider = options.CreateServices(module.Infrastructure, options.Configuration).BuildServiceProvider();
        using var scope = provider.CreateScope();
        if (scope.ServiceProvider.GetService(type!) is not DbContext context)
        {
            yield return $"{name} must be registered in module services.";
            yield break;
        }

        foreach (var aggregate in aggregates)
        {
            var persistence = ReadPersistence.Find(module, aggregate);
            foreach (var violation in Validate(persistence, type!, context, scope.ServiceProvider))
            {
                yield return violation;
            }
        }
    }

    internal static IEnumerable<string> Validate(ReadPersistence read, Type contextType, DbContext context, IServiceProvider services)
    {
        if (read.Contract is not { IsInterface: true } || !IsReadRepository(read.Contract))
        {
            yield return $"{read.Aggregate.FullName} must declare Application interface '{read.ContractName}'.";
        }

        if (read.Model is not { IsAbstract: false }
            || PersistenceTypes.FindBase(read.Model, typeof(ReadDbModel<>)) is null)
        {
            yield return $"{read.Aggregate.FullName} must declare '{read.ModelName}'.";
        }
        else if (context.Model.FindEntityType(read.Model) is null)
        {
            yield return $"{read.ModelName} must be mapped in '{contextType.FullName}'.";
        }

        if (read.Repository is not { IsAbstract: false })
        {
            yield return $"{read.Aggregate.FullName} must declare '{read.RepositoryName}'.";
            yield break;
        }

        var repositoryBase = PersistenceTypes.FindBase(read.Repository, typeof(EfReadRepository<,,>));
        if (repositoryBase is null
            || repositoryBase.GenericTypeArguments[0] != contextType
            || repositoryBase.GenericTypeArguments[2] != read.Model)
        {
            yield return $"{read.RepositoryName} must use '{contextType.Name}' and '{read.ModelName}' through EfReadRepository.";
        }

        if (read.Contract is not null
            && (!read.Contract.IsAssignableFrom(read.Repository)
                || services.GetService(read.Contract)?.GetType() != read.Repository))
        {
            yield return $"{read.RepositoryName} must implement and be registered as '{read.ContractName}'.";
        }
    }

    private static bool IsReadRepository(Type contract)
    {
        return contract.GetInterfaces().Append(contract)
            .Any(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadRepository<>));
    }
}
