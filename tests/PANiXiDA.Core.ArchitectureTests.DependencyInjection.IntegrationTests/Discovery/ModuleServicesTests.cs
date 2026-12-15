using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.DependencyInjection.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.DependencyInjection.IntegrationTests.Discovery;

public sealed class ModuleServicesTests
{
    [Fact(DisplayName = "Default registration passes configuration, optional arguments and module services")]
    public void Create_WithConventionalRegistration_PopulatesTheCollection()
    {
        var options = new DependencyInjectionOptions();
        options.Configuration["Region"] = "west";

        var services = ModuleServices.Create(typeof(ModuleServicesTests).Assembly, options.Configuration);

        services.Single().ImplementationInstance.ShouldBe("west-42");
    }
}

internal static class Registration
{
    public static void AddInfrastructure(IServiceCollection services, IConfiguration configuration, object? unused, int count = 42)
    {
        unused.ShouldBeNull();
        services.AddSingleton($"{configuration["Region"]}-{count}");
    }

    public static void AddInfrastructure(IServiceCollection services) => throw new NotSupportedException();

    public static void AddInfrastructure(object other, IConfiguration configuration) => throw new NotSupportedException();

    public static void AddInfrastructure(IServiceCollection services, object other) => throw new NotSupportedException();
}
