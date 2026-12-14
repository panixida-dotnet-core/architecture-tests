using Microsoft.EntityFrameworkCore;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Persistence.Features.Orders.Read.DbModels;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.DbContexts;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Persistence.Core;

internal sealed class ShopReadDbContext(DbContextOptions<ShopReadDbContext> options)
    : ReadDbContext<ShopReadDbContext>(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var model = modelBuilder.Entity<OrderReadDbModel>();
        model.ToTable("orders", "shop");
        model.Property(order => order.Quantity).HasConversion<long>();
    }
}
