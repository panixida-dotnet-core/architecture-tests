using PANiXiDA.Core.Infrastructure.Persistence.Ef.DbContexts;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;

internal static class PersistenceTypes
{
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
