using Microsoft.EntityFrameworkCore;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.DbContexts;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;

internal static class PersistenceTypes
{
    private const string WriteContextSuffix = "WriteDbContext";

    internal static Type[] Contexts(PersistenceModule module)
    {
        return [.. module.Infrastructure.GetTypes().Where(type => !type.IsAbstract && typeof(DbContext).IsAssignableFrom(type))];
    }

    internal static bool IsWriteContext(Type type) => type.Name.EndsWith(WriteContextSuffix, StringComparison.Ordinal);

    internal static bool IsReadContext(Type? type)
    {
        return type is { IsAbstract: false } && FindBase(type, typeof(ReadDbContext<>)) is not null;
    }

    internal static Type? FindBase(Type type, Type definition)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == definition)
            {
                return current;
            }
        }

        return null;
    }
}
