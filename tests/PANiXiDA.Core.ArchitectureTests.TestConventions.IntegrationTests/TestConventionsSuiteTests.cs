using PANiXiDA.Core.ArchitectureTests.TestConventions.IntegrationTests.Fixtures;

namespace PANiXiDA.Core.ArchitectureTests.TestConventions.IntegrationTests;

public sealed class TestConventionsSuiteTests
{
    [Fact(DisplayName = "All six conventions accept matching physical sources and skip sorting validators")]
    public void Discover_WithMirroredSources_PassesEveryCheck()
    {
        using var repository = new ModuleRepository();
        File.WriteAllText(repository.Endpoint, string.Empty);

        var suite = repository.Discover();

        suite.ValidateHandlerFiles();
        suite.ValidateHandlerMethods();
        suite.ValidateValidatorFiles();
        suite.ValidateIntegrationFiles();
        suite.ValidateIntegrationMethods();
        suite.ValidateEndpointFiles();
    }

    [Fact(DisplayName = "Missing files fail their own checks and do not duplicate method violations")]
    public void Discover_WithMissingSources_ReportsOnlyFileFailures()
    {
        using var repository = new ModuleRepository();
        File.Move(repository.Handler, repository.Handler + ".moved");
        File.WriteAllText(repository.Validator, "// [Fact] void Check() { }");
        File.Delete(repository.Integration);
        File.Delete(repository.Endpoint);

        var suite = repository.Discover();

        Should.Throw<InvalidOperationException>(suite.ValidateHandlerFiles).Message.ShouldContain("HandlerTests.cs");
        Should.Throw<InvalidOperationException>(suite.ValidateValidatorFiles).Message.ShouldContain("ValidatorTests.cs");
        Should.Throw<InvalidOperationException>(suite.ValidateIntegrationFiles).Message.ShouldContain("CacheTests.cs");
        Should.Throw<InvalidOperationException>(suite.ValidateEndpointFiles).Message.ShouldContain("SubmitTests.cs");
        suite.ValidateHandlerMethods();
        suite.ValidateIntegrationMethods();
    }

    [Fact(DisplayName = "Test names must match the contract in the correct physical file")]
    public void Discover_WithInsufficientNames_ReportsBothShortages()
    {
        using var repository = new ModuleRepository();
        File.WriteAllText(repository.Handler, "class Tests { [Fact] void Handle_Should_First() { } }");
        File.WriteAllText(repository.Integration, string.Empty);

        var suite = repository.Discover();

        suite.ValidateHandlerFiles();
        suite.ValidateIntegrationFiles();
        Should.Throw<InvalidOperationException>(suite.ValidateHandlerMethods).Message.ShouldContain("expected 2");
        Should.Throw<InvalidOperationException>(suite.ValidateIntegrationMethods).Message.ShouldContain("Save_Should_");
    }
}
