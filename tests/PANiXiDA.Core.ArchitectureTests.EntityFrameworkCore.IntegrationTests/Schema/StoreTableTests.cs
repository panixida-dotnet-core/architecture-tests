using Microsoft.EntityFrameworkCore;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Fixtures;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Persistence.Core;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Schema;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Schema;

public sealed class StoreTableTests
{
    [Fact(DisplayName = "Only matching read columns reject shadow properties")]
    public void Compare_WithShadowProperties_RejectsOnlyTheMatchedReadProperty()
    {
        using var shadow = new ShadowContext();
        using var write = new ShopWriteDbContext(Shop.Options<ShopWriteDbContext>());
        var actual = Table(shadow);
        var expected = Table(write);

        var violations = actual.Compare(expected, ProviderColumns.IsSystemColumn).ToArray();

        violations.Length.ShouldBe(2);
        violations.ShouldContain("shop.orders.Quantity: read column must be represented by a CLR property.");
        violations.ShouldContain("shop.orders.Extra: read model maps a column absent from the write table.");
        expected.Compare(actual, ProviderColumns.IsSystemColumn).Single().ShouldContain("missing a persisted column");
    }

    private static StoreTable Table(DbContext context)
    {
        return new StoreTable(context.Model.GetRelationalModel().Tables.Single(), context.GetType().Name, context.Database.ProviderName);
    }

    private sealed class ShadowContext() : DbContext(Shop.Options<ShadowContext>())
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var row = modelBuilder.Entity<Row>();
            row.ToTable("orders", "shop");
            row.Property<long>("Quantity");
            row.Property<int>("Extra");
        }
    }

    private sealed class Row
    {
        public Guid Id { get; set; }

        public string? Note { get; set; }
    }
}
