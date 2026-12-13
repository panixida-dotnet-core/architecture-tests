using PANiXiDA.Core.ArchitectureTests.IntegrationTests.Fixtures;
using PANiXiDA.Core.ArchitectureTests.Validation;

namespace PANiXiDA.Core.ArchitectureTests.IntegrationTests.Discovery;

public sealed class AssemblyCatalogTests
{
    [Fact(DisplayName = "Missing and misnamed binaries fail even when the corresponding project exists")]
    public void Load_WithInvalidHostAssembly_Fails()
    {
        using var repository = new SampleRepository("Invalid");

        Should.Throw<FileNotFoundException>(() => repository.Discover().Validate(ArchitectureRule.ModuleCompleteness))
            .Message.ShouldContain("Invalid.Host");

        Directory.CreateDirectory(repository.Output);
        File.Copy(typeof(ArchitectureSuite).Assembly.Location, Path.Combine(repository.Output, "Invalid.Host.dll"));
        Should.Throw<InvalidOperationException>(() => repository.Discover().Validate(ArchitectureRule.ModuleCompleteness))
            .Message.ShouldContain("Invalid.Host");
    }
}
