using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests;

public sealed class EntityFrameworkSuiteTests
{
    [Fact(DisplayName = "The extension loads the same production layers from an explicit repository root")]
    public void Discover_WithProjects_LoadsTheirRuntimeAssemblies()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var prefix = $"Test{Guid.NewGuid():N}.Catalog";
            var source = directory.CreateSubdirectory("src");
            foreach (var layer in new[] { "Domain", "Application", "Infrastructure" })
            {
                var name = $"{prefix}.{layer}";
                File.WriteAllText(Path.Combine(source.FullName, name + ".csproj"), "<Project />");
                LoadAssembly(directory.FullName, name, layer == "Infrastructure");
            }

            var discovered = new List<string?>();
            var options = new EntityFrameworkOptions
            {
                CreateServices = (assembly, _) =>
                {
                    discovered.Add(assembly.GetName().Name);
                    return new ServiceCollection();
                }
            };
            var tests = directory.CreateSubdirectory("tests");

            var suite = EntityFrameworkSuite.Discover(tests.FullName, options, "..", "Template");
            suite.ValidateReadDatabaseSchema();
            suite.ValidateDefaultSorting();

            discovered.Single().ShouldBe($"{prefix}.Infrastructure");
        }
        finally
        {
            directory.Delete(true);
        }
    }

    private static void LoadAssembly(string directory, string name, bool includeContext)
    {
        var assembly = new PersistedAssemblyBuilder(new AssemblyName(name), typeof(object).Assembly);
        var module = assembly.DefineDynamicModule(name);
        if (includeContext)
        {
            module.DefineType("CatalogContext", TypeAttributes.Public, typeof(DbContext)).CreateType();
        }

        var path = Path.Combine(directory, name + ".dll");
        assembly.Save(path);
        using var stream = File.OpenRead(path);
        AssemblyLoadContext.Default.LoadFromStream(stream);
    }
}
