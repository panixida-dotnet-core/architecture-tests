using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.DependencyInjection.Discovery;
using PANiXiDA.Core.ArchitectureTests.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.DependencyInjection;

/// <summary>Configures the module services used by the generated tests.</summary>
public class DependencyInjectionOptions
{
    /// <summary>Gets the in-memory settings passed to module registration.</summary>
    public IConfiguration Configuration { get; private set; } = new ConfigurationBuilder().AddInMemoryCollection().Build();

    /// <summary>Creates a fresh service collection per module.</summary>
    public Func<Assembly, IConfiguration, IServiceCollection> CreateServices { get; set; } = ModuleServices.Create;

    internal DependencyInjectionOptions WithHostSettings(ProjectCatalog projects)
    {
        var host = projects.Projects.Values.SingleOrDefault(project => project.Layer == projects.Profile.HostLayer);
        var options = (DependencyInjectionOptions)MemberwiseClone();
        options.Configuration = OfflineConfiguration.Create(host?.FilePath, Configuration);
        return options;
    }
}
