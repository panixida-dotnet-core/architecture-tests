using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Schema;

internal static class ReadDatabaseSchema
{
    private const string WriteContextSuffix = "WriteDbContext";

    internal static IEnumerable<string> Check(PersistenceModule module, EntityFrameworkOptions options)
    {
        var contexts = module.Infrastructure.GetTypes()
            .Where(type => !type.IsAbstract && typeof(DbContext).IsAssignableFrom(type))
            .ToArray();
        using var provider = options.CreateServices(module.Infrastructure, options.Configuration).BuildServiceProvider();
        using var scope = provider.CreateScope();
        var writeTables = contexts.Where(type => type.Name.EndsWith(WriteContextSuffix, StringComparison.Ordinal))
            .SelectMany(Tables)
            .ToDictionary(table => table.Key);

        foreach (var read in contexts.Where(PersistenceTypes.IsReadContext).SelectMany(Tables))
        {
            if (!writeTables.TryGetValue(read.Key, out var write))
            {
                yield return $"{read.Context}: read table '{read.Name}' has no matching write table.";
                continue;
            }

            foreach (var violation in read.Compare(write, options.IgnoreColumn))
            {
                yield return violation;
            }
        }

        IEnumerable<StoreTable> Tables(Type type)
        {
            var context = (DbContext)scope.ServiceProvider.GetRequiredService(type);
            return context.Model.GetRelationalModel().Tables.Select(table =>
                new StoreTable(table, context.GetType().Name, context.Database.ProviderName));
        }
    }
}
