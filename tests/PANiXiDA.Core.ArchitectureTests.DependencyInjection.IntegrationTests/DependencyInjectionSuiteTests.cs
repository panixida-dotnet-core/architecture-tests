using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;
using Microsoft.Extensions.DependencyInjection;

namespace PANiXiDA.Core.ArchitectureTests.DependencyInjection.IntegrationTests;

public sealed class DependencyInjectionSuiteTests
{
    [Fact(DisplayName = "Module registration checks both local layers and ignores unrelated contracts")]
    public void Discover_WithModuleAssemblies_RequiresEachLocalInterface()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var source = root.CreateSubdirectory("src");
            var module = $"Store{Guid.NewGuid():N}.Catalog";
            var domain = DefineLayer(source, module, "Domain").GetType("IDomain", true)!;
            var application = DefineLayer(source, module, "Application").GetType("IApplication", true)!;
            var assembly = DefineLayer(source, module, "Infrastructure", domain, application, typeof(IMarker));
            var implementation = assembly.GetType("Service", true)!;
            var services = new ServiceCollection();
            services.AddTransient(domain, implementation);
            var options = new DependencyInjectionOptions
            {
                CreateServices = (infrastructure, _) =>
                {
                    infrastructure.ShouldBe(assembly);
                    return services;
                }
            };

            var suite = DependencyInjectionSuite.Discover(root.FullName, options);
            var failure = Should.Throw<InvalidOperationException>(suite.ValidateRegistrations);

            failure.Message.ShouldContain(application.Name);
            failure.Message.ShouldNotContain(domain.Name);
            services.AddScoped(application, implementation);
            suite.ValidateRegistrations();

            var host = source.CreateSubdirectory("entrypoint");
            File.WriteAllText(Path.Combine(host.FullName, "Shop.Host.csproj"), "<Project />");
            File.WriteAllText(Path.Combine(host.FullName, "appsettings.json"), """
                { "Media": { "S3Storage": { "BucketName": "unused" } } }
                """);
            const string Bucket = "Media:S3Storage:BucketName";
            options.CreateServices = (_, configuration) =>
            {
                configuration[Bucket].ShouldBe("architecture-tests");
                return services;
            };

            DependencyInjectionSuite.Discover(root.FullName, options).ValidateRegistrations();
            options.Configuration[Bucket].ShouldBeNull();
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact(DisplayName = "A module without local implementations does not need a registration method")]
    public void Discover_WithoutLocalImplementations_DoesNotCreateServices()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var source = root.CreateSubdirectory("src");
            var module = $"Store{Guid.NewGuid():N}.Empty";
            DefineLayer(source, module, "Domain");
            DefineLayer(source, module, "Application");
            DefineLayer(source, module, "Infrastructure", typeof(IMarker));

            var suite = DependencyInjectionSuite.Discover(root.FullName, new DependencyInjectionOptions());

            suite.ValidateRegistrations();
        }
        finally
        {
            root.Delete(true);
        }
    }

    private static Assembly DefineLayer(DirectoryInfo source, string module, string layer, params Type[] interfaces)
    {
        var name = $"{module}.{layer}";
        File.WriteAllText(Path.Combine(source.FullName, name + ".csproj"), "<Project />");
        var assembly = new PersistedAssemblyBuilder(new AssemblyName(name), typeof(object).Assembly);
        var builder = assembly.DefineDynamicModule(name);
        if (interfaces.Length == 0)
        {
            builder.DefineType("I" + layer, TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Interface).CreateType();
        }
        else
        {
            builder.DefineType("Service", TypeAttributes.Public, typeof(object), interfaces).CreateType();
        }

        using var stream = new MemoryStream();
        assembly.Save(stream);
        stream.Position = 0;
        return AssemblyLoadContext.Default.LoadFromStream(stream);
    }

    public interface IMarker;
}
