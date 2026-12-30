namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

internal sealed record BoundMapping(MappingSource Source, Type Endpoint, Type Group, string[] GroupAuthorization)
{
    internal static BoundMapping Bind(MappingSource source, Type endpoint, IReadOnlyDictionary<string, string[]> groups)
    {
        var contract = endpoint.GetInterfaces().FirstOrDefault(type =>
            type.IsGenericType && type.GetGenericTypeDefinition() == Type.GetType(HttpContracts.GroupedEndpoint))
            ?? throw new InvalidOperationException($"{endpoint.FullName} must implement IEndpoint<TGroup>.");
        var group = contract.GetGenericArguments()[0];
        var declarations = groups.GetValueOrDefault(group.FullName!) ?? [];
        return new BoundMapping(source, endpoint, group, declarations);
    }
}
