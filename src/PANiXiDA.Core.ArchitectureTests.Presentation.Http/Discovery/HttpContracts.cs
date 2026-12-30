namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

internal static class HttpContracts
{
    internal const string AssemblyName = "PANiXiDA.Core.Presentation.Http";
    internal const string Namespace = AssemblyName + ".Endpoints";
    internal const string Endpoint = "IEndpoint";
    internal const string Group = "IEndpointGroup";
    internal const string Builder = Namespace + ".EndpointMapBuilder";
    internal const string GroupContract = Namespace + "." + Group + ", " + AssemblyName;
    internal const string EndpointContract = Namespace + "." + Endpoint + ", " + AssemblyName;
    internal const string GroupedEndpoint = Namespace + "." + Endpoint + "`1, " + AssemblyName;
}
