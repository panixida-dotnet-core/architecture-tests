using PANiXiDA.Core.ArchitectureTests.Domain.IntegrationTests.Fixtures;

namespace PANiXiDA.Core.ArchitectureTests.Domain.IntegrationTests;

public sealed class DomainModulesTests
{
    [Fact(DisplayName = "An external identifier matches an aggregate in a different Domain assembly even without test files")]
    public void ValidateIdentifierOwners_WithExternalReference_UsesAllDomainAssemblies()
    {
        using var repository = new DomainRepository();
        repository.AddDomain("""
            using PANiXiDA.Core.Domain.Identifiers;
            namespace External;
            internal readonly struct InvoiceId : IStronglyTypedId { }
            """);
        Directory.Delete(repository.Tests, true);

        var modules = DomainModules.Discover(Path.GetDirectoryName(repository.Tests)!);

        modules.ValidateIdentifierOwners();
    }

    [Fact(DisplayName = "Incomplete modules still contribute identifiers and a same-module name alone cannot establish ownership")]
    public void ValidateIdentifierOwners_WithWrongLocalTypeAndAbsentOwner_ReportsSortedIdentifiers()
    {
        using var repository = new DomainRepository();
        repository.AddDomain("""
            using PANiXiDA.Core.Domain.Identifiers;
            using PANiXiDA.Core.Domain.Entities;
            namespace External;
            internal sealed class Purchase : Entity<LocalKey> { }
            internal readonly struct PurchaseId : IStronglyTypedId { }
            internal readonly struct LocalKey : IStronglyTypedId { }
            internal abstract class LineId : IStronglyTypedId { }
            internal readonly struct InvoiceID : IStronglyTypedId { }
            internal interface IMarker : IStronglyTypedId { }
            """);

        var modules = DomainModules.Discover(repository.Tests);

        var lines = Should.Throw<InvalidOperationException>(modules.ValidateIdentifierOwners).Message.Split(Environment.NewLine);
        lines.Length.ShouldBe(3);
        lines[0].ShouldStartWith("External.InvoiceID ");
        lines[1].ShouldStartWith("External.LineId ");
        lines[2].ShouldStartWith("External.PurchaseId ");
    }

    [Fact(DisplayName = "A concrete entity in another module can own an identifier even when its own key has a different name")]
    public void ValidateIdentifierOwners_WithEntityOwner_AcceptsExternalReference()
    {
        using var repository = new DomainRepository();
        repository.AddDomain("""
            using PANiXiDA.Core.Domain.Entities;
            internal sealed class Tax : Entity<int> { }
            """);
        repository.AddDomain("""
            using PANiXiDA.Core.Domain.Identifiers;
            internal readonly struct TaxId : IStronglyTypedId { }
            """);

        DomainModules.Discover(repository.Tests).ValidateIdentifierOwners();
    }
}
