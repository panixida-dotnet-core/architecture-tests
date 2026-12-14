using System.Reflection;
using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Domain.Discovery;

internal static class DomainTypes
{
    private const string CoreAssembly = "PANiXiDA.Core.Domain";
    private const string AggregateRoot = CoreAssembly + ".AggregateRoots.IAggregateRoot";
    private const string Entity = CoreAssembly + ".Entities.IEntity";
    private const string ValueObject = CoreAssembly + ".ValueObjects.ValueObject";
    private const string Identifier = CoreAssembly + ".Identifiers.IStronglyTypedId";
    private const string Enumeration = CoreAssembly + ".Enumerations.Enumeration`1";

    internal static IEnumerable<Type> Discover(ProjectCatalog catalog)
    {
        return catalog.Modules
            .Where(module => catalog.Profile.RequiredLayers.All(layer => catalog.Projects.ContainsKey($"{module}.{layer}")))
            .Select(module => catalog.Require($"{module}.{Layer.Domain}"))
            .SelectMany(project => Assembly.Load(new AssemblyName(project.Name)).GetTypes())
            .Where(IsDomainType)
            .OrderBy(type => type.FullName, StringComparer.Ordinal);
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
