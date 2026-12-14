using PANiXiDA.Core.Application.Persistence;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Orders.Abstractions;

internal interface IOrdersReadRepository : IReadRepository<Guid>;
