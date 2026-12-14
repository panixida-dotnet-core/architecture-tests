using PANiXiDA.Core.ArchitectureTests.Domain.IntegrationTests.Fixtures;

namespace PANiXiDA.Core.ArchitectureTests.Domain.IntegrationTests;

public sealed class DomainSuiteTests
{
    [Fact(DisplayName = "Both checks share one snapshot of physical sources outside compiled test projects")]
    public void Discover_WithUncompiledSources_ReadsSnapshotOnce()
    {
        using var repository = new DomainRepository();

        var suite = DomainSuite.Discover(repository.Tests);
        File.Delete(repository.Invoice);

        suite.ValidateTestFiles();
        suite.ValidateTestMethods();
    }

    [Fact(DisplayName = "A misplaced file fails the file convention and is skipped by the method convention")]
    public void Discover_WithMisplacedFile_ReportsOnlyTheMissingFile()
    {
        using var repository = new DomainRepository();
        File.Move(repository.Invoice, Path.Combine(repository.Tests, "InvoiceTests.cs"));

        var suite = DomainSuite.Discover(repository.Tests, "..", "Modular");

        Should.Throw<InvalidOperationException>(suite.ValidateTestFiles).Message
            .ShouldContain(Path.Combine("Modules", "Sales", "Store.Sales.UnitTests", "Domain", "InvoiceTests.cs"));
        suite.ValidateTestMethods();
    }

    [Fact(DisplayName = "An existing file without a Fact or Theory fails both checks for an aggregate with methods")]
    public void Discover_WithEmptyFile_ReportsFileAndMissingNames()
    {
        using var repository = new DomainRepository();
        File.WriteAllText(repository.Invoice, "class InvoiceTests { void Pay_Should_First() { } }");

        var suite = DomainSuite.Discover(repository.Tests);

        Should.Throw<InvalidOperationException>(suite.ValidateTestFiles).Message.ShouldContain("InvoiceTests.cs");
        Should.Throw<InvalidOperationException>(suite.ValidateTestMethods).Message.ShouldContain("found 0");
    }

    [Fact(DisplayName = "Two theory data rows and a method in another file cannot satisfy two overloads")]
    public void Discover_WithInsufficientNames_ReportsOverloadCount()
    {
        using var repository = new DomainRepository();
        File.WriteAllText(repository.Invoice, "class Tests { [Theory, InlineData(1), InlineData(2)] void Pay_Should_Work(int n) { } }");
        File.WriteAllText(Path.Combine(repository.Domain, "OtherTests.cs"), "class Other { [Fact] void Pay_Should_Work() { } }");

        var suite = DomainSuite.Discover(repository.Tests);

        suite.ValidateTestFiles();
        Should.Throw<InvalidOperationException>(suite.ValidateTestMethods).Message
            .ShouldContain("Invoice.Pay: expected 2 test method(s) starting with 'Pay_Should_', found 1");
    }

    [Fact(DisplayName = "Both rules fail if no complete module supplies a concrete domain type")]
    public void Discover_WithoutCompleteModules_FailsBothChecks()
    {
        using var repository = new DomainRepository();
        repository.RemoveLayer("Contracts");

        var suite = DomainSuite.Discover(repository.Tests);

        Should.Throw<InvalidOperationException>(suite.ValidateTestFiles).Message.ShouldContain("No concrete domain types");
        Should.Throw<InvalidOperationException>(suite.ValidateTestMethods).Message.ShouldContain("No concrete domain types");
    }

    [Fact(DisplayName = "Template modules participate without a Contracts layer")]
    public void Discover_WithTemplateProfile_UsesFourLayers()
    {
        using var repository = new DomainRepository();
        repository.RemoveLayer("Contracts");
        File.Delete(repository.Invoice);

        var suite = DomainSuite.Discover(repository.Tests, profile: "Template");

        Should.Throw<InvalidOperationException>(suite.ValidateTestFiles).Message.ShouldContain("InvoiceTests.cs");
    }
}
