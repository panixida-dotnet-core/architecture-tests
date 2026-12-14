using Microsoft.Extensions.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.DependencyInjection.Validation;

namespace PANiXiDA.Core.ArchitectureTests.DependencyInjection.UnitTests;

public sealed class DependencyInjectionSuiteTests
{
    [Fact(DisplayName = "Discovery checks its arguments before loading any module assemblies")]
    public void Discover_WithInvalidArguments_Throws()
    {
        var options = new DependencyInjectionOptions();

        Should.Throw<ArgumentException>(() => DependencyInjectionSuite.Discover(" ", options));
        Should.Throw<ArgumentNullException>(() => DependencyInjectionSuite.Discover(".", null!));
        Should.Throw<ArgumentNullException>(() => DependencyInjectionSuite.Discover(".", options, null!));
        Should.Throw<ArgumentNullException>(() => DependencyInjectionSuite.Discover(".", options, "", null!));
    }

    [Fact(DisplayName = "An empty set of contract implementations cannot pass")]
    public void ValidateRegistrations_WithoutImplementations_Fails()
    {
        var suite = new DependencyInjectionSuite([]);

        Should.Throw<InvalidOperationException>(suite.ValidateRegistrations).Message.ShouldContain("No Infrastructure implementations");
    }

    [Fact(DisplayName = "Each implementation needs its own registration in the final collection")]
    public void ValidateRegistrations_AfterRemoval_ReportsTheMissingPair()
    {
        var services = new ServiceCollection();
        services.AddTransient<IComparable, string>();
        var suite = new DependencyInjectionSuite([new AbstractionRegistration(typeof(IComparable), typeof(string), services)]);
        suite.ValidateRegistrations();

        services.Clear();

        var failure = Should.Throw<InvalidOperationException>(suite.ValidateRegistrations);
        failure.Message.ShouldContain("System.String");
        failure.Message.ShouldContain("System.IComparable");
    }
}
