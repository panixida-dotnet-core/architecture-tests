using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Orders.Abstractions;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Persistence.Core;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Persistence.Features.Orders.Read;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Fixtures;

internal static class Shop
{
    private const string ConnectionString = "Host=localhost;Database=architecture_tests";

    internal static PersistenceModule Module { get; } = new("Sample.Shop", typeof(Order).Assembly,
        typeof(IOrdersReadRepository).Assembly, typeof(ShopReadDbContext).Assembly);

    internal static EntityFrameworkSuite Suite(Action<IServiceCollection> configure)
    {
        var options = new EntityFrameworkOptions
        {
            CreateServices = (_, _) =>
            {
                var services = Services();
                configure(services);
                return services;
            }
        };

        return new EntityFrameworkSuite([Module], options);
    }

    internal static IServiceCollection Services()
    {
        var services = new ServiceCollection();
        services.AddDbContext<ShopReadDbContext>(builder => builder.UseNpgsql(ConnectionString));
        services.AddScoped(_ => new ShopWriteDbContext(Options<ShopWriteDbContext>()));
        services.AddScoped<IOrdersReadRepository, OrdersReadRepository>();
        return services;
    }

    internal static DbContextOptions<T> Options<T>() where T : DbContext
    {
        return new DbContextOptionsBuilder<T>().UseNpgsql(ConnectionString).Options;
    }
}
