using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Aggregates;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Fixtures;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Orders.Abstractions;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Persistence.Core;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Persistence.Features.Orders.Read;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read.Models;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Aggregates;

public sealed class AggregateReadPersistenceTests
{
    [Fact(DisplayName = "An aggregate resolves its mapped read repository from a fresh module scope")]
    public void ValidateAggregateReadPersistence_WithRegisteredRepository_Passes()
    {
        var suite = Shop.Suite(services => services.AddScoped<IOrdersReadRepository>(provider =>
            new OrdersReadRepository(provider.GetRequiredService<ShopReadDbContext>())));

        suite.ValidateAggregateReadPersistence();
    }

    [Fact(DisplayName = "A module with no aggregates does not require a read context")]
    public void Check_WithoutAggregates_SkipsRegistration()
    {
        var module = Shop.Module with { Domain = typeof(string).Assembly };

        AggregateReadPersistence.Check(module, new EntityFrameworkOptions()).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Aggregate checks do not resolve services for modules without aggregate roots")]
    public void ValidateAggregatePersistence_WithoutAggregates_SkipsServiceDiscovery()
    {
        var empty = Shop.Module with { Domain = typeof(string).Assembly };
        var suite = new EntityFrameworkSuite([empty], new EntityFrameworkOptions());

        suite.ValidateAggregateReadPersistence();
        suite.ValidateAggregateRepositories();
        suite.ValidateAggregateConfigurations();
    }

    [Fact(DisplayName = "The read context must match the module name and namespace")]
    public void Check_WithWrongContextName_ReportsExpectedLocation()
    {
        var module = Shop.Module with { Name = "Sample.Inventory" };

        AggregateReadPersistence.Check(module, new EntityFrameworkOptions()).Single()
            .ShouldContain("Persistence.Core.InventoryReadDbContext");
    }

    [Fact(DisplayName = "An unregistered read context fails before repository resolution")]
    public void ValidateAggregateReadPersistence_WithoutContext_Fails()
    {
        var suite = Shop.Suite(services => services.RemoveAll<ShopReadDbContext>());

        Should.Throw<InvalidOperationException>(suite.ValidateAggregateReadPersistence).Message.ShouldContain("must be registered");
    }

    [Fact(DisplayName = "Removing the interface registration invalidates the read repository")]
    public void ValidateAggregateReadPersistence_WithoutInterfaceRegistration_Fails()
    {
        var suite = Shop.Suite(services => services.RemoveAll<IOrdersReadRepository>());

        Should.Throw<InvalidOperationException>(suite.ValidateAggregateReadPersistence).Message.ShouldContain("IOrdersReadRepository");
    }

    [Fact(DisplayName = "A failing final factory registration is not hidden by an earlier descriptor")]
    public void ValidateAggregateReadPersistence_WithFailingFactory_PropagatesFailure()
    {
        var suite = Shop.Suite(services => services.AddScoped<IOrdersReadRepository>(_ => throw new InvalidOperationException("factory")));

        Should.Throw<InvalidOperationException>(suite.ValidateAggregateReadPersistence).Message.ShouldBe("factory");
    }

    [Fact(DisplayName = "Missing read components report the complete expected names")]
    public void Validate_WithoutComponents_ReportsAllThree()
    {
        var read = ReadPersistence.Find(Shop.Module, typeof(Person));

        var failures = Validate(read);

        failures.Length.ShouldBe(3);
        failures[0].ShouldContain("People.Abstractions.IPeopleReadRepository");
        failures[1].ShouldContain("Persistence.Features.People.Read.DbModels.PersonReadDbModel");
        failures[2].ShouldContain("Persistence.Features.People.Read.PeopleReadRepository");
    }

    [Fact(DisplayName = "Matching names cannot substitute for read persistence types")]
    public void Validate_WithWrongTypes_ReportsContractModelAndRepository()
    {
        var read = ReadPersistence.Find(Shop.Module, typeof(Order)) with
        {
            Contract = typeof(IEnumerable<int>),
            Model = typeof(Order),
            Repository = typeof(Order)
        };

        var failures = Validate(read);

        failures.Length.ShouldBe(4);
        failures[0].ShouldContain("Application interface");
        failures[1].ShouldContain("OrderReadDbModel");
        failures[2].ShouldContain("EfReadRepository");
        failures[3].ShouldContain("must implement");
    }

    [Fact(DisplayName = "A declared read model must be mapped and agree with the repository generic argument")]
    public void Validate_WithUnmappedModel_ReportsBothViolations()
    {
        var read = ReadPersistence.Find(Shop.Module, typeof(Order)) with { Model = typeof(OtherModel) };

        var failures = Validate(read);

        failures.Length.ShouldBe(2);
        failures[0].ShouldContain("must be mapped");
        failures[1].ShouldContain("EfReadRepository");
    }

    [Fact(DisplayName = "The first repository argument must match the discovered read context")]
    public void Validate_WithOtherContextAndMissingContract_ReportsBothViolations()
    {
        var read = ReadPersistence.Find(Shop.Module, typeof(Order)) with { Contract = null };

        var failures = Validate(read, typeof(ShopWriteDbContext));

        failures.Length.ShouldBe(2);
        failures[0].ShouldContain("Application interface");
        failures[1].ShouldContain("ShopWriteDbContext");
    }

    private static string[] Validate(ReadPersistence read, Type? expectedContext = null)
    {
        using var provider = Shop.Services().BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopReadDbContext>();
        return [.. AggregateReadPersistence.Validate(read, expectedContext ?? context.GetType(), context, scope.ServiceProvider)];
    }

    private sealed class Person;

    internal sealed class OtherModel : ReadDbModel<Guid>;
}
