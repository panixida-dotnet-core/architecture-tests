using System.Xml.Linq;

namespace PANiXiDA.Core.ArchitectureTests.IntegrationTests.Fixtures;

internal static class PersistenceConsumer
{
    private const string PersistencePackage = "PANiXiDA.Core.Infrastructure.Persistence.Ef";

    internal static void AddPersistence(SampleRepository repository)
    {
        AddSource(repository, "Orders.Domain", """
            using PANiXiDA.Core.Domain.AggregateRoots;
            using PANiXiDA.Core.Domain.DomainEvents;
            namespace Store.Orders.Domain;
            public sealed class Order : IAggregateRoot
            {
                public int Id { get; set; }
                public System.Collections.Generic.IReadOnlyCollection<DomainEvent> GetDomainEvents() => [];
                public void ClearDomainEvents() => throw new System.NotSupportedException();
            }
            """);
        AddSource(repository, "Orders.Application", """
            namespace Store.Orders.Application.Orders.Abstractions;
            public interface IOrdersReadRepository : PANiXiDA.Core.Application.Persistence.IReadRepository<int>;
            """);
        AddSource(repository, "Orders.Infrastructure", """
            using Microsoft.EntityFrameworkCore;
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;
            using PANiXiDA.Core.Infrastructure.Persistence.Ef.DbContexts;
            using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read;
            using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read.Models;
            using Store.Orders.Application.Orders.Abstractions;
            using Store.Orders.Domain;
            using Store.Orders.Infrastructure.Persistence.Features.Orders.Write;
            using Store.Orders.Infrastructure.Persistence.Core;
            using Store.Orders.Infrastructure.Persistence.Features.Orders.Read;
            using Store.Orders.Infrastructure.Persistence.Features.Orders.Read.DbModels;
            namespace Store.Orders.Infrastructure.Persistence.Core
            {
                public sealed class OrdersReadDbContext(DbContextOptions<OrdersReadDbContext> options)
                    : ReadDbContext<OrdersReadDbContext>(options)
                {
                    protected override void OnModelCreating(ModelBuilder model) => model.Entity<OrderReadDbModel>().ToTable("orders");
                }

                public sealed class OrdersWriteDbContext(DbContextOptions<OrdersWriteDbContext> options) : DbContext(options)
                {
                    protected override void OnModelCreating(ModelBuilder model)
                    {
                        model.Entity<OrderReadDbModel>().ToTable("orders");
                        model.Entity<Order>().ToTable("aggregate_orders");
                    }
                }

                public static class Registration
                {
                    public static void AddInfrastructure(IServiceCollection services, IConfiguration config)
                    {
                        services.AddDbContext<OrdersReadDbContext>(builder => builder.UseNpgsql(config["Database"]));
                        services.AddDbContext<OrdersWriteDbContext>(builder => builder.UseNpgsql(config["Database"]));
                        services.AddScoped<IOrdersReadRepository, OrdersReadRepository>();
                        services.AddScoped<OrdersRepository>();
                    }
                }
            }
            namespace Store.Orders.Infrastructure.Persistence.Features.Orders.Write
            {
                public sealed class OrdersRepository;
            }
            namespace Store.Orders.Infrastructure.Persistence.Features.Orders.Read.DbModels
            {
                public sealed class OrderReadDbModel : ReadDbModel<int>;
            }
            namespace Store.Orders.Infrastructure.Persistence.Features.Orders.Read
            {
                public sealed class OrdersReadRepository(OrdersReadDbContext context)
                    : EfReadRepository<OrdersReadDbContext, int, OrderReadDbModel>(context), IOrdersReadRepository;
            }
            """);
        AddSource(repository, "Shipping.Infrastructure", """
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;
            namespace Store.Shipping.Infrastructure;
            public static class Registration
            {
                public static void AddInfrastructure(IServiceCollection services, IConfiguration config)
                {
                    if (config["Database"] is null) throw new System.InvalidOperationException();
                }
            }
            """);
        File.WriteAllText(Path.Combine(repository.Tests, "Settings.cs"), """
            using PANiXiDA.Core.ArchitectureTests.DependencyInjection;
            using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore;
            namespace PANiXiDA.Core.ArchitectureTests.Generated;
            public sealed partial class DependencyInjectionChecks
            {
                static partial void Configure(DependencyInjectionOptions options)
                {
                    options.Configuration["Database"] = "Host=localhost;Database=sample";
                }
            }
            public sealed partial class EntityFrameworkChecks
            {
                static partial void Configure(EntityFrameworkOptions options)
                {
                    options.RequireDefaultSorting = true;
                    options.Configuration["Database"] = "Host=localhost;Database=sample";
                }
            }
            """);
    }

    private static void AddSource(SampleRepository repository, string project, string source)
    {
        var file = repository.ProjectFile(project);
        var xml = XDocument.Load(file);
        xml.Root!.Add(new XElement("ItemGroup", new XElement("PackageReference",
            new XAttribute("Include", PersistencePackage), new XAttribute("ExcludeAssets", "analyzers"))));
        xml.Save(file);
        File.WriteAllText(Path.Combine(repository.ProjectDirectory(project), "Persistence.cs"), source);
    }
}
