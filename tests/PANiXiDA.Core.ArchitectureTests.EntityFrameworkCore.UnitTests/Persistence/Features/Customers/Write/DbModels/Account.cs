using Microsoft.AspNetCore.Identity;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Persistence.Features.Customers.Write.DbModels;

internal sealed class Account : IdentityUser<Guid>;
