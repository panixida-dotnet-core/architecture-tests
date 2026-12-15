using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.DependencyInjection.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.DependencyInjection;

/// <summary>Configures the module services used by the generated tests.</summary>
public class DependencyInjectionOptions
{
    /// <summary>Gets the in-memory settings passed to module registration.</summary>
    public IConfiguration Configuration { get; } = new ConfigurationBuilder().AddInMemoryCollection().Build();

    /// <summary>Creates a fresh service collection per module.</summary>
    public Func<Assembly, IConfiguration, IServiceCollection> CreateServices { get; set; } = ModuleServices.Create;
}
