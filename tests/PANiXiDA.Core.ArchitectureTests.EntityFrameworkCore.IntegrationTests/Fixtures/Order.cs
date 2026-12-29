using System.Collections.ObjectModel;
using PANiXiDA.Core.Domain.AggregateRoots;
using PANiXiDA.Core.Domain.DomainEvents;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Fixtures;

internal sealed class Order : IAggregateRoot
{
    public IReadOnlyCollection<DomainEvent> GetDomainEvents() => ReadOnlyCollection<DomainEvent>.Empty;

    public void ClearDomainEvents() => throw new NotSupportedException();
}
