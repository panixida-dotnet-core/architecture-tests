using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read.Models;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.IntegrationTests.Persistence.Features.Orders.Read.DbModels;

internal sealed class OrderReadDbModel : ReadDbModel<Guid>
{
    public int Quantity { get; set; }

    public string? Note { get; set; }
}
