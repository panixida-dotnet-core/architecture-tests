using System.Reflection;
using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Domain.Discovery;

internal static class DomainTypes
{
    private const string CoreAssembly = "PANiXiDA.Core.Domain";
    private const string AggregateRoot = CoreAssembly + ".AggregateRoots.IAggregateRoot";
    private const string Entity = CoreAssembly + ".Entities.IEntity";
    private const string EntityBase = CoreAssembly + ".Entities.Entity`1";
    private const string ValueObject = CoreAssembly + ".ValueObjects.ValueObject";
    private const string Identifier = CoreAssembly + ".Identifiers.IStronglyTypedId";
    private const string Enumeration = CoreAssembly + ".Enumerations.Enumeration`1";

    internal static IEnumerable<Type> Discover(ProjectCatalog catalog)
    {
        return catalog.Modules
            .Where(catalog.IsComplete)
            .Select(module => catalog.Require($"{module}.{Layer.Domain}"))
            .SelectMany(Load)
            .Where(IsDomainType)
            .OrderBy(type => type.FullName, StringComparer.Ordinal);
    }

    internal static Type[] Load(ProductionProject project) => Assembly.Load(new AssemblyName(project.Name)).GetTypes();

    internal static bool IsIdentifier(Type type)
    {
        return !type.IsInterface && type.GetInterfaces().Any(contract => contract.FullName == Identifier && IsMarker(contract));
    }

    internal static Type? OwnedIdentifier(Type type)
    {
        if (type is not { IsClass: true, IsAbstract: false }
            || !type.GetInterfaces().Any(contract => contract.FullName == Entity && IsMarker(contract)))
        {
            return null;
        }

        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == Type.GetType($"{EntityBase}, {CoreAssembly}"))
            {
                return current.GetGenericArguments()[0];
            }
        }

        return null;
    }

    internal static bool IsDomainType(Type type)
    {
        if (type.IsAbstract)
        {
            return false;
        }

        if (type.GetInterfaces().Any(IsMarker))
        {
            return true;
        }

        for (var current = type; current is not null; current = current.BaseType)
        {
            if (IsMarker(current.IsGenericType ? current.GetGenericTypeDefinition() : current))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsMarker(Type type)
    {
        return type.FullName is AggregateRoot or Entity or ValueObject or Identifier or Enumeration
            && type == Type.GetType($"{type.FullName}, {CoreAssembly}");
    }
}
