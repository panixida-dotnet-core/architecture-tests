using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

internal sealed record PresentationModule(string AssemblyName, Type[] Aggregates, Type[] Groups)
{
    private const string AggregateRoot = "PANiXiDA.Core.Domain.AggregateRoots.IAggregateRoot, PANiXiDA.Core.Domain";

    internal Type[] Endpoints { get; init; } = [];

    internal static PresentationModule Load(RuntimeModule module)
    {
        var name = module.Project(Layer.Presentation).Name;
        var aggregates = ConcreteTypes(module.Load(Layer.Domain).GetTypes(), Type.GetType(AggregateRoot));
        var types = module.Load(Layer.Presentation).GetTypes()
            .Where(type => type.Namespace?.StartsWith(name + ".", StringComparison.Ordinal) == true).ToArray();
        return new PresentationModule(name, [.. aggregates], [.. ConcreteTypes(types, Type.GetType(HttpContracts.GroupContract))])
        {
            Endpoints = [.. ConcreteTypes(types, Type.GetType(HttpContracts.EndpointContract))]
        };
    }

    internal static IEnumerable<Type> ConcreteTypes(Type[] types, Type? contract)
    {
        return types.Where(type => type is { IsClass: true, IsAbstract: false } && contract?.IsAssignableFrom(type) == true);
    }
}
