using Microsoft.Extensions.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.DependencyInjection.Validation;

namespace PANiXiDA.Core.ArchitectureTests.DependencyInjection.UnitTests.Validation;

public sealed class AbstractionRegistrationTests
{
    [Fact(DisplayName = "Only descriptors for the exact contract and implementation count")]
    public void IsRegistered_WithFactoriesAndWrongMappings_RequiresAnExactDescriptor()
    {
        var services = new ServiceCollection();
        var registration = new AbstractionRegistration(typeof(IStore), typeof(Store), services);
        services.AddScoped<Store>();
        services.AddScoped<IStore, Other>();
        services.AddSingleton<IStore>(new Other());
        services.AddScoped<IStore>(_ => throw new NotSupportedException());

        registration.IsRegistered.ShouldBeFalse();
        services.AddSingleton<IStore>(new Store());
        registration.IsRegistered.ShouldBeTrue();
        services.Clear();
        services.AddScoped<IStore, Store>();
        registration.IsRegistered.ShouldBeTrue();
    }

    private interface IStore;

    private sealed class Store : IStore;

    private sealed class Other : IStore;
}
