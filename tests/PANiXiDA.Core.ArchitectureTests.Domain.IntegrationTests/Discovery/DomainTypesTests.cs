using PANiXiDA.Core.ArchitectureTests.Domain.Discovery;
using PANiXiDA.Core.ArchitectureTests.Domain.IntegrationTests.Fixtures;

namespace PANiXiDA.Core.ArchitectureTests.Domain.IntegrationTests.Discovery;

public sealed class DomainTypesTests
{
    [Fact(DisplayName = "All five concrete domain markers include indirect bases and exclude abstract classes")]
    public void IsDomainType_WithDomainAssembly_RecognizesOnlyConcreteModels()
    {
        var names = DomainAssemblies.Domain.GetTypes().Where(DomainTypes.IsDomainType)
            .Select(type => type.Name).Order(StringComparer.Ordinal);

        names.ShouldBe(["Amount", "Invoice", "InvoiceId", "Line", "Status"]);
    }

    [Fact(DisplayName = "The same fully qualified marker names in another assembly do not identify domain types")]
    public void IsDomainType_WithForeignMarkers_RejectsLookalikes()
    {
        DomainAssemblies.Foreign.GetTypes().Where(DomainTypes.IsDomainType).ShouldBeEmpty();
        DomainAssemblies.Foreign.GetTypes().Where(DomainTypes.IsIdentifier).ShouldBeEmpty();
        DomainAssemblies.Foreign.GetTypes().Select(DomainTypes.OwnedIdentifier).OfType<Type>().ShouldBeEmpty();
    }
}
