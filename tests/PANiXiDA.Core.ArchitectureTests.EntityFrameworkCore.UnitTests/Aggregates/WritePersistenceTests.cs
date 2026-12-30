using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Aggregates;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Aggregates;

public sealed class WritePersistenceTests
{
    [Fact(DisplayName = "Missing and ambiguous write repositories fail before registration matching")]
    public void RepositoryViolations_WithoutUniqueRepository_ReportsCount()
    {
        Create().RepositoryViolations().Single().ShouldContain("found 0");
        Create(typeof(FirstRepository), typeof(SecondRepository)).RepositoryViolations().Single().ShouldContain("found 2");
    }

    [Fact(DisplayName = "A descriptor can name the repository as either implementation or service type")]
    public void RepositoryViolations_WithDescriptors_OnlyMatchesServiceOrImplementationType()
    {
        var write = Create(typeof(FirstRepository));
        write.Services.AddSingleton<IStore>(new FirstRepository());
        write.Services.AddScoped<IStore, SecondRepository>();

        write.RepositoryViolations().ShouldNotBeEmpty();
        write.Services.AddScoped<IStore, FirstRepository>();
        write.RepositoryViolations().ShouldBeEmpty();
        write.Services.Clear();
        write.Services.AddScoped<FirstRepository>(_ => throw new NotSupportedException());
        write.RepositoryViolations().ShouldBeEmpty();
    }

    [Fact(DisplayName = "A write model alone cannot replace a declaration for the same aggregate")]
    public void ConfigurationViolations_WithUnrelatedConfiguration_RequiresAnExplicitMapping()
    {
        var write = Create(typeof(OtherConfiguration), typeof(FirstRepository));
        write.Entities.Add(typeof(Order));

        write.ConfigurationViolations().Single().ShouldContain("must declare");
        write.Inline.Value.Add(nameof(Order));
        write.ConfigurationViolations().ShouldBeEmpty();
    }

    [Fact(DisplayName = "A matching configuration does not need an inline declaration")]
    public void ConfigurationViolations_WithMatchingConfiguration_DoesNotReadSource()
    {
        var write = Create(typeof(OtherConfiguration)) with { Aggregate = typeof(FirstRepository) };
        write.Entities.Add(typeof(FirstRepository));

        write.ConfigurationViolations().ShouldBeEmpty();
        write.Inline.IsValueCreated.ShouldBeFalse();
    }

    [Fact(DisplayName = "A single configuration can explicitly map multiple types regardless of interface order")]
    public void ConfigurationViolations_WithMultipleInterfaces_MatchesEachConfiguredType()
    {
        var write = Create(typeof(OrderConfiguration));
        write.Entities.UnionWith([typeof(Order), typeof(OrderLine)]);

        write.ConfigurationViolations().ShouldBeEmpty();
        (write with { Aggregate = typeof(OrderLine) }).ConfigurationViolations().ShouldBeEmpty();
        write.Inline.IsValueCreated.ShouldBeFalse();
    }

    [Fact(DisplayName = "An inline alias cannot substitute a configuration for a different type")]
    public void ConfigurationViolations_WithSeparateAliasConfiguration_RequiresAggregateDeclaration()
    {
        var write = Create(typeof(OtherConfiguration)) with { AlternateName = nameof(FirstRepository) };
        write.Entities.Add(typeof(FirstRepository));

        write.ConfigurationViolations().Single().ShouldContain("must declare");
    }

    [Fact(DisplayName = "An alternate entity must be present in both the inline declaration and actual model")]
    public void ConfigurationViolations_WithAlternateName_RequiresBothChecks()
    {
        var write = Create() with { AlternateName = "OrderRow" };

        write.ConfigurationViolations().Count().ShouldBe(2);
        write.Inline.Value.Add("OrderRow");
        write.ConfigurationViolations().Single().ShouldContain("must be mapped");
        write.Entities.Add(typeof(OrderRow));
        write.ConfigurationViolations().ShouldBeEmpty();
    }

    private static WritePersistence Create(params Type[] candidates) =>
        new(typeof(Order), candidates, new ServiceCollection(), [], new Lazy<HashSet<string>>(() => []), null);

    internal interface IStore;

    internal sealed class FirstRepository : IStore;

    private sealed class SecondRepository : IStore;

    internal sealed class Order;

    internal sealed class OrderLine;

    internal sealed class OrderRow;

    internal sealed class OrderConfiguration : IEntityTypeConfiguration<OrderLine>, IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<OrderLine> builder) => throw new NotSupportedException();

        public void Configure(EntityTypeBuilder<Order> builder) => throw new NotSupportedException();
    }

    internal sealed class OtherConfiguration : IEntityTypeConfiguration<FirstRepository>
    {
        public void Configure(EntityTypeBuilder<FirstRepository> builder) => throw new NotSupportedException();
    }
}
