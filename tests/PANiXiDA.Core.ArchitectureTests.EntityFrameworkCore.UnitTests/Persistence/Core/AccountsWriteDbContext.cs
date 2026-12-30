using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Persistence.Features.Customers.Write.DbModels;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Persistence.Features.Orders.Write.DbModels;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Persistence.Core;

internal sealed class AccountsWriteDbContext(DbContextOptions<AccountsWriteDbContext> options)
    : IdentityDbContext<Account, Membership, Guid>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<Account>().ToTable("accounts");
        builder.Entity<Membership>().ToTable("memberships");
    }
}
