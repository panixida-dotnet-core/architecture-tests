using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;
using PANiXiDA.Core.Domain.AggregateRoots;
using PANiXiDA.Core.Domain.DomainEvents;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Discovery;

public sealed class PersistenceModuleTests
{
    [Fact(DisplayName = "Concrete aggregates are discovered in ordinal full name order")]
    public void Aggregates_WithAbstractBaseAndSubclasses_ReturnsOnlyConcreteTypes()
    {
        var assembly = typeof(PersistenceModuleTests).Assembly;
        var module = new PersistenceModule("Store", assembly, assembly, assembly);

        var aggregates = module.Aggregates;

        aggregates.ShouldBe([typeof(Customer), typeof(Order)]);
    }

    internal abstract class Root : IAggregateRoot
    {
        public IReadOnlyCollection<DomainEvent> GetDomainEvents() => throw new NotSupportedException();

        public void ClearDomainEvents() => throw new NotSupportedException();
    }

    internal sealed class Order : Root;

    internal sealed class Customer : Root;
}
