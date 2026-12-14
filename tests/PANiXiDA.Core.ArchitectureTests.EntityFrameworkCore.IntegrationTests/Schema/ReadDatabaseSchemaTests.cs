using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Fixtures;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Persistence.Core;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Schema;

public sealed class ReadDatabaseSchemaTests
{
    [Fact(DisplayName = "A converter can make different CLR properties share the same storage type")]
    public void ValidateReadDatabaseSchema_WithEquivalentColumns_Passes()
    {
        var suite = new EntityFrameworkSuite([Shop.Module], new EntityFrameworkOptions
        {
            CreateServices = (_, _) => Shop.Services()
        });

        suite.ValidateReadDatabaseSchema();
    }

    [Fact(DisplayName = "Matching table names in different schemas cannot satisfy the comparison")]
    public void ValidateReadDatabaseSchema_WithWrongSchema_ReportsMissingTable()
    {
        var suite = Shop.Suite(services => services.AddScoped<ShopWriteDbContext>(_ => new OtherSchemaContext()));

        Should.Throw<InvalidOperationException>(suite.ValidateReadDatabaseSchema).Message
            .ShouldContain("read table 'shop.orders' has no matching write table");
    }

    [Fact(DisplayName = "Storage type, nullability and column set differences are reported together")]
    public void ValidateReadDatabaseSchema_WithIncompatibleColumns_ReportsEachDifference()
    {
        var suite = Shop.Suite(services => services.AddScoped<ShopWriteDbContext>(_ => new DriftContext()));

        var message = Should.Throw<InvalidOperationException>(suite.ValidateReadDatabaseSchema).Message;

        message.ShouldContain("shop.orders.Note: expected String, nullable=False, read model has String, nullable=True");
        message.ShouldContain("shop.orders.Quantity: expected Int32, nullable=False, read model has Int64, nullable=False");
        message.ShouldContain("shop.orders.Id: read model maps a column absent");
        message.ShouldContain("shop.orders.Key: read model is missing");
    }

    [Fact(DisplayName = "A custom column policy receives the EF provider and the persisted name")]
    public void ValidateReadDatabaseSchema_WithCustomColumnPolicy_UsesPolicyForBothModels()
    {
        var options = new EntityFrameworkOptions
        {
            CreateServices = (_, _) => Shop.Services().AddScoped<ShopWriteDbContext>(_ => new DriftContext()),
            IgnoreColumn = (provider, name) => provider == "Npgsql.EntityFrameworkCore.PostgreSQL"
                && name is "Id" or "Key" or "Quantity" or "Note"
        };

        new EntityFrameworkSuite([Shop.Module], options).ValidateReadDatabaseSchema();
    }

    private sealed class OtherSchemaContext() : ShopWriteDbContext(Shop.Options<OtherSchemaContext>())
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Row>().ToTable("orders", "other").HasKey(row => row.Key);
        }
    }

    private sealed class DriftContext() : ShopWriteDbContext(Shop.Options<DriftContext>())
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Row>().ToTable("orders", "shop").HasKey(row => row.Key);
        }
    }

    private sealed class Row
    {
        public Guid Key { get; set; }

        public int Quantity { get; set; }

        public required string Note { get; set; }
    }
}
