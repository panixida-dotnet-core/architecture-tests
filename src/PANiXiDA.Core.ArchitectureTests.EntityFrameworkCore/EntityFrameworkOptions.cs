using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Schema;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore;

/// <summary>Configures the services and relational metadata used by the generated tests.</summary>
public sealed class EntityFrameworkOptions
{
    /// <summary>Gets the in-memory settings passed to module registration.</summary>
    public IConfiguration Configuration { get; } = new ConfigurationBuilder().AddInMemoryCollection().Build();

    /// <summary>Creates a fresh service collection per module. Register custom context factories as scoped services here.</summary>
    public Func<Assembly, IConfiguration, IServiceCollection> CreateServices { get; set; } = ModuleServices.Create;

    /// <summary>Determines which columns to ignore by EF provider name and store column name.</summary>
    public Func<string?, string, bool> IgnoreColumn { get; set; } = ProviderColumns.IsSystemColumn;
}
