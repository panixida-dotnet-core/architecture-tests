using Microsoft.EntityFrameworkCore;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Persistence.Core;

internal class ShopWriteDbContext(DbContextOptions options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StoredOrder>().ToTable("orders", "shop");
    }

    private sealed class StoredOrder
    {
        public Guid Id { get; set; }

        public long Quantity { get; set; }

        public string? Note { get; set; }
    }
}
