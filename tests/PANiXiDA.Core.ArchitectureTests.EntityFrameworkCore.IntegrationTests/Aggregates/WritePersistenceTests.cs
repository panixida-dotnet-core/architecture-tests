using Microsoft.Extensions.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Fixtures;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Persistence.Features.Orders.Write;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Aggregates;

public sealed class WritePersistenceTests
{
    [Fact(DisplayName = "A registered write repository and mapped alternate entity satisfy both aggregate checks")]
    public void Validate_WithWriteRootAndAlternateMapping_Passes()
    {
        var options = new EntityFrameworkOptions
        {
            CreateServices = (_, _) => Shop.Services().AddScoped<OrdersRepository>(),
            AlternateInlineEntityName = aggregate => "Stored" + aggregate.Name
        };
        var suite = new EntityFrameworkSuite([Shop.Module], options);

        suite.ValidateAggregateRepositories();
        suite.ValidateAggregateConfigurations();
    }

    [Fact(DisplayName = "A module without a write context cannot satisfy an aggregate mapping")]
    public void ValidateAggregateConfigurations_WithoutWriteContext_ReportsBothMissingRequirements()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var module = Shop.Module with { Infrastructure = typeof(string).Assembly, ProjectDirectory = directory.FullName };
            var options = new EntityFrameworkOptions { CreateServices = (_, _) => new ServiceCollection() };
            var suite = new EntityFrameworkSuite([module], options);

            var message = Should.Throw<InvalidOperationException>(suite.ValidateAggregateConfigurations).Message;

            message.ShouldContain("must declare");
            message.ShouldContain("must be mapped");
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact(DisplayName = "An unregistered repository and an unmapped aggregate fail independently")]
    public void Validate_WithoutRegistrationOrMapping_ReportsBothFailures()
    {
        var suite = Shop.Suite(_ => { });

        Should.Throw<InvalidOperationException>(suite.ValidateAggregateRepositories).Message.ShouldContain(nameof(OrdersRepository));
        Should.Throw<InvalidOperationException>(suite.ValidateAggregateConfigurations).Message.ShouldContain("must be mapped");
    }
}
