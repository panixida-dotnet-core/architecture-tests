using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Persistence.Features.Customers.Write.DbModels;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Persistence.Features.Customers.Write.Mappers;

internal static class AccountMapper
{
    public static PersistenceModuleTests.Customer Map(Account account) => throw new NotSupportedException();

    public static Account Map(PersistenceModuleTests.Customer customer) => throw new NotSupportedException();
}
