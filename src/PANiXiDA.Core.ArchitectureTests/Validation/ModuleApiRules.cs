using Mono.Cecil;
using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Validation;

internal static class ModuleApiRules
{
    private const string ApiSuffix = "Api";

    internal static void Check(ProjectCatalog catalog, string outputDirectory)
    {
        using var hierarchy = new TypeHierarchy(outputDirectory);
        var contracts = catalog.Modules.Where(catalog.IsComplete)
            .SelectMany(module => hierarchy.Load($"{module}.{Layer.Contracts}").Types
                .Where(type => type.IsInterface && type.IsPublic && type.Name.EndsWith(ApiSuffix, StringComparison.Ordinal))
                .Select(contract => (Contract: contract, Presentation: $"{module}.{Layer.Presentation}")))
            .ToArray();
        if (contracts.Length == 0)
        {
            return;
        }

        var implementations = contracts.ToDictionary(entry => entry.Contract, _ => new List<string>());
        var projects = catalog.ModuleProjects.Append(catalog.Host).Append(catalog.Common);
        var classes = projects.SelectMany(project => hierarchy.Load(project.Name).GetTypes()).Where(IsConcreteClass);
        foreach (var type in classes)
        {
            foreach (var contract in hierarchy.Ancestors(type).Where(implementations.ContainsKey))
            {
                implementations[contract].Add(type.Module.Assembly.Name.Name);
            }
        }

        var violations = contracts
            .Where(entry => !implementations[entry.Contract].SequenceEqual([entry.Presentation]))
            .Select(entry => $"{entry.Contract.FullName} must have exactly one implementation in {entry.Presentation}.")
            .ToArray();
        if (violations.Length > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, violations));
        }
    }

    private static bool IsConcreteClass(TypeDefinition type)
    {
        return type.IsClass && !type.IsAbstract && !type.IsValueType;
    }
}
