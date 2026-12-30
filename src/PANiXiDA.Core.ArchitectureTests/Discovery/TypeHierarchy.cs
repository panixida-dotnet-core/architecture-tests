using Mono.Cecil;

namespace PANiXiDA.Core.ArchitectureTests.Discovery;

internal sealed class TypeHierarchy(string outputDirectory) : IDisposable
{
    private const string AssemblyPattern = "*.dll";

    private readonly Dictionary<string, string> _paths = Directory.EnumerateFiles(outputDirectory, AssemblyPattern)
        .ToDictionary(path => Path.GetFileNameWithoutExtension(path), StringComparer.Ordinal);
    private readonly Dictionary<string, ModuleDefinition> _modules = new(StringComparer.Ordinal);

    internal ModuleDefinition Load(string name)
    {
        if (!_modules.TryGetValue(name, out var module))
        {
            if (!_paths.TryGetValue(name, out var path))
            {
                throw new FileNotFoundException($"Required assembly '{name}' was not built in '{outputDirectory}'.");
            }

            module = ModuleDefinition.ReadModule(path);
            _modules.Add(name, module);
            if (module.Assembly.Name.Name != name)
            {
                throw new InvalidOperationException($"Assembly at '{path}' must be named '{name}'.");
            }
        }

        return module;
    }

    internal IEnumerable<TypeDefinition> Ancestors(TypeDefinition implementation)
    {
        var visited = new HashSet<TypeDefinition>();
        var pending = new Stack<TypeDefinition>();
        pending.Push(implementation);
        while (pending.TryPop(out var type))
        {
            foreach (var parent in Parents(type))
            {
                if (visited.Add(parent))
                {
                    yield return parent;
                    pending.Push(parent);
                }
            }
        }
    }

    private IEnumerable<TypeDefinition> Parents(TypeDefinition type)
    {
        if (type.BaseType != null && Resolve(type.BaseType) is { } baseType)
        {
            yield return baseType;
        }

        foreach (var contract in type.Interfaces)
        {
            if (Resolve(contract.InterfaceType) is { } parent)
            {
                yield return parent;
            }
        }
    }

    private TypeDefinition? Resolve(TypeReference reference)
    {
        var definition = reference.GetElementType();
        if (definition is TypeDefinition local)
        {
            return local;
        }

        var name = definition.Scope.Name;
        return _paths.ContainsKey(name) ? Load(name).GetType(definition.FullName) : null;
    }

    public void Dispose()
    {
        foreach (var module in _modules.Values)
        {
            module.Dispose();
        }
    }
}
