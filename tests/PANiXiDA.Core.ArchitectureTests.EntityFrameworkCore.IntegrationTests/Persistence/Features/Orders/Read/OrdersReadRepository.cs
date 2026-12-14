using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Orders.Abstractions;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Persistence.Core;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Persistence.Features.Orders.Read.DbModels;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Persistence.Features.Orders.Read;

internal sealed class OrdersReadRepository(ShopReadDbContext context)
    : EfReadRepository<ShopReadDbContext, Guid, OrderReadDbModel>(context), IOrdersReadRepository;
