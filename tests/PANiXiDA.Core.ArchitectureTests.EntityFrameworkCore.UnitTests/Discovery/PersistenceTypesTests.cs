using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.DbContexts;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Discovery;

public sealed class PersistenceTypesTests
{
    [Fact(DisplayName = "Missing, abstract and unrelated classes cannot be read contexts")]
    public void IsReadContext_WithoutConcreteReadContext_ReturnsFalse()
    {
        PersistenceTypes.IsReadContext(null).ShouldBeFalse();
        PersistenceTypes.IsReadContext(typeof(ReadDbContext<>)).ShouldBeFalse();
        PersistenceTypes.IsReadContext(typeof(string)).ShouldBeFalse();
    }
}
