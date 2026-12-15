namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

internal sealed record EndpointMapping(string Endpoint, string[] Methods, string Name, string Route, string Version)
{
    private const string NameProperty = "Name";
    private const string RouteProperty = "Route";
    private const string VersionProperty = "ApiVersion";
    private const char Separator = '/';

    internal static EndpointMapping Create(MappingSource source, Type endpoint)
    {
        var contract = endpoint.GetInterfaces().FirstOrDefault(type =>
            type.IsGenericType && type.GetGenericTypeDefinition() == Type.GetType(HttpContracts.GroupedEndpoint))
            ?? throw new InvalidOperationException($"{endpoint.FullName} must implement IEndpoint<TGroup>.");
        var group = contract.GetGenericArguments()[0];
        var instance = Activator.CreateInstance(endpoint, nonPublic: true)!;
        var groupInstance = Activator.CreateInstance(group, nonPublic: true)!;
        var endpointType = Type.GetType(HttpContracts.EndpointContract, throwOnError: true)!;
        var groupType = Type.GetType(HttpContracts.GroupContract, throwOnError: true)!;
        var name = source.ExplicitName ?? (string)endpointType.GetProperty(NameProperty)!.GetValue(instance)!;
        var groupRoute = (string)groupType.GetProperty(RouteProperty)!.GetValue(groupInstance)!;
        var route = (string)endpointType.GetProperty(RouteProperty)!.GetValue(instance)!;
        var version = groupType.GetProperty(VersionProperty)!.GetValue(groupInstance)!.ToString()!;
        var segments = (groupRoute + Separator + route).Split(Separator, StringSplitOptions.RemoveEmptyEntries);
        return new EndpointMapping(source.Endpoint, source.Methods, name, Separator + string.Join(Separator, segments), version);
    }
}
