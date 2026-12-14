using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Fixtures;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Persistence.Core;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Validation;

public sealed class ContextRegistrationsTests
{
    [Fact(DisplayName = "Every concrete context needs a descriptor even without a conventional suffix")]
    public void ValidateDatabaseContexts_WithUnregisteredTypes_ReportsThemAll()
    {
        var suite = Shop.Suite(services => services.RemoveAll<ShopReadDbContext>());

        var message = Should.Throw<InvalidOperationException>(suite.ValidateDatabaseContexts).Message;

        message.ShouldContain(nameof(ShopReadDbContext));
        message.ShouldContain("DriftContext");
        message.ShouldNotContain(nameof(ShopWriteDbContext));
    }

    [Fact(DisplayName = "Checking a context descriptor never invokes its factory")]
    public void ValidateDatabaseContexts_WithThrowingFactories_DoesNotResolveServices()
    {
        var suite = Shop.Suite(services =>
        {
            foreach (var type in Shop.Module.Infrastructure.GetTypes()
                .Where(type => !type.IsAbstract && typeof(Microsoft.EntityFrameworkCore.DbContext).IsAssignableFrom(type)))
            {
                services.AddTransient(type, _ => throw new NotSupportedException());
            }
        });

        suite.ValidateDatabaseContexts();
    }

    [Fact(DisplayName = "No database contexts is a failed discovery")]
    public void ValidateDatabaseContexts_WithoutAnyContexts_Fails()
    {
        var module = Shop.Module with { Infrastructure = typeof(string).Assembly };

        Should.Throw<InvalidOperationException>(() =>
            new EntityFrameworkSuite([module], new EntityFrameworkOptions()).ValidateDatabaseContexts()).Message.ShouldContain("No database contexts");
    }
}
