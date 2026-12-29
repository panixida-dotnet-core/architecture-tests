using System.Reflection;
using System.Text.Json;
using PANiXiDA.Core.Application.Messaging.Mediator.Contracts;
using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Application.Discovery;

internal static class QueryTypes
{
    private const string Libraries = "libraries";
    private const string LibraryType = "type";
    private const string Project = "project";
    private const char VersionSeparator = '/';
    private const string AssemblyExtension = ".dll";
    private const string DependencyManifest = ".deps.json";

    internal static Type[] Discover(string directory, string testAssembly)
    {
        using var file = File.OpenRead(Path.Combine(directory, testAssembly + DependencyManifest));
        using var manifest = JsonDocument.Parse(file);
        return [.. manifest.RootElement.GetProperty(Libraries).EnumerateObject()
            .Where(library => library.Value.TryGetProperty(LibraryType, out var kind) && kind.GetString() == Project)
            .Select(library => library.Name.Split(VersionSeparator)[0])
            .Where(name => name != testAssembly && ProductionProject.IdentifyLayer(name) != Layer.Other)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .Select(name => Assembly.Load(AssemblyName.GetAssemblyName(Path.Combine(directory, name + AssemblyExtension))))
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => Contracts(type).Any())];
    }

    internal static IEnumerable<Type> Contracts(Type type)
    {
        return type.GetInterfaces().Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IQuery<>));
    }
}
