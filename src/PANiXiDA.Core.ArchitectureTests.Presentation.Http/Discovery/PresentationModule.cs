using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

internal sealed record PresentationModule(string AssemblyName, Type[] Aggregates, Type[] Groups)
{
    private const string AggregateRoot = "PANiXiDA.Core.Domain.AggregateRoots.IAggregateRoot, PANiXiDA.Core.Domain";
    private const string EndpointGroup = "PANiXiDA.Core.Presentation.Http.Endpoints.IEndpointGroup, PANiXiDA.Core.Presentation.Http";

    internal static PresentationModule Load(RuntimeModule module)
    {
        var name = module.Project(Layer.Presentation).Name;
        var aggregates = ConcreteTypes(module.Load(Layer.Domain).GetTypes(), Type.GetType(AggregateRoot));
        var groups = ConcreteTypes(module.Load(Layer.Presentation).GetTypes(), Type.GetType(EndpointGroup))
            .Where(type => type.Namespace?.StartsWith(name + ".", StringComparison.Ordinal) == true);
        return new PresentationModule(name, [.. aggregates], [.. groups]);
    }

    internal static IEnumerable<Type> ConcreteTypes(Type[] types, Type? contract)
    {
        return types.Where(type => type is { IsClass: true, IsAbstract: false } && contract?.IsAssignableFrom(type) == true);
    }
}
