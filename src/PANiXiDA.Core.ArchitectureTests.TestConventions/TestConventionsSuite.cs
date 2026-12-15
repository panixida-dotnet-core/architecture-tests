using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Domain.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;
using PANiXiDA.Core.ArchitectureTests.TestConventions.Discovery;
using PANiXiDA.Core.ArchitectureTests.TestConventions.Validation;

namespace PANiXiDA.Core.ArchitectureTests.TestConventions;

/// <summary>Checks physical test files and method names for module production types.</summary>
public sealed class TestConventionsSuite
{
    private readonly TestGroup _handlers;
    private readonly TestGroup _validators;
    private readonly TestGroup _implementations;
    private readonly TestGroup _endpoints;

    private TestConventionsSuite(RuntimeModule[] modules, string repository)
    {
        var files = new Lazy<HashSet<string>>(() => TestSources.Files(repository));
        var application = new Lazy<Type[]>(() => [.. modules.SelectMany(module => ProductionTypes.ApplicationClasses(module.Load(Layer.Application)))]);
        _handlers = new TestGroup("Application handlers", () => application.Value
            .Select(type => (Type: type, Contracts: ProductionTypes.Handlers(type)))
            .Where(pair => pair.Contracts.Length > 0)
            .Select(pair => TestTarget.Unit(pair.Type, pair.Contracts, repository, files.Value)));
        _validators = new TestGroup("Application validators", () => application.Value.Where(ProductionTypes.IsValidator)
            .Select(type => TestTarget.Unit(type, [], repository, files.Value)));
        _implementations = new TestGroup("Infrastructure implementations of Application interfaces", () => modules
            .SelectMany(module => RuntimeModule.Implementations(module.Load(Layer.Infrastructure), module.Load(Layer.Application)))
            .Select(pair => TestTarget.Integration(pair.Implementation, pair.Contracts, repository)));
        _endpoints = new TestGroup("Presentation endpoints", () => modules
            .SelectMany(module => ProductionTypes.Endpoints(module.Load(Layer.Presentation)))
            .Select(type => TestTarget.Functional(type, repository)));
    }

    /// <summary>Discovers the production modules and shares source discovery between related checks.</summary>
    public static TestConventionsSuite Discover(string testDirectory, string root = "", string profile = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(testDirectory);
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(profile);
        var modules = RuntimeModule.Discover(testDirectory, root, profile);
        var source = modules[0].Project(Layer.Application).SourceRoot;
        return new TestConventionsSuite(modules, Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(source))!);
    }

    /// <summary>Requires a nonempty unit test file for each handler.</summary>
    public void ValidateHandlerFiles() => _handlers.ValidateFiles(requireTest: true);

    /// <summary>Compares handler contract overload counts with test method names.</summary>
    public void ValidateHandlerMethods() => _handlers.ValidateMethods();

    /// <summary>Requires a nonempty unit test file for each validator except sorting validators.</summary>
    public void ValidateValidatorFiles() => _validators.ValidateFiles(requireTest: true);

    /// <summary>Requires integration test files for implementations of local Application interfaces.</summary>
    public void ValidateIntegrationFiles() => _implementations.ValidateFiles(requireTest: false);

    /// <summary>Compares implemented interface overload counts with integration test method names.</summary>
    public void ValidateIntegrationMethods() => _implementations.ValidateMethods();

    /// <summary>Requires a functional test file for each endpoint.</summary>
    public void ValidateEndpointFiles() => _endpoints.ValidateFiles(requireTest: false);
}
