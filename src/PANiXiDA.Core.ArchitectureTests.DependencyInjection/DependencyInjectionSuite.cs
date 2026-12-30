using PANiXiDA.Core.ArchitectureTests.DependencyInjection.Validation;
using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.DependencyInjection;

/// <summary>Checks the registrations produced by each module's composition root.</summary>
public sealed class DependencyInjectionSuite
{
    private readonly AbstractionRegistration[] _registrations;

    internal DependencyInjectionSuite(AbstractionRegistration[] registrations)
    {
        _registrations = registrations;
    }

    /// <summary>Collects implementations of the module's own Domain and Application interfaces.</summary>
    public static DependencyInjectionSuite Discover(string testDirectory, DependencyInjectionOptions options,
        string root = "", string profile = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(testDirectory);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(profile);
        var modules = RuntimeModule.Discover(testDirectory, root, profile);
        var configured = options.WithHostSettings(modules[0].Projects);
        return new DependencyInjectionSuite([.. modules.SelectMany(Registrations)]);

        IEnumerable<AbstractionRegistration> Registrations(RuntimeModule module)
        {
            var infrastructure = module.Load(Layer.Infrastructure);
            var services = configured.CreateServices(infrastructure, configured.Configuration);
            return RuntimeModule.Implementations(infrastructure, module.Load(Layer.Domain), module.Load(Layer.Application))
                .SelectMany(pair => pair.Contracts.Select(contract => new AbstractionRegistration(contract, pair.Implementation, services)));
        }
    }

    /// <summary>Requires each implementation to be registered as its contract by type or instance.</summary>
    public void ValidateRegistrations()
    {
        if (_registrations.Length == 0)
        {
            throw new InvalidOperationException("No Infrastructure implementations of Domain or Application interfaces discovered.");
        }

        var missing = _registrations.Where(entry => !entry.IsRegistered)
            .OrderBy(entry => entry.Contract.FullName, StringComparer.Ordinal)
            .ThenBy(entry => entry.Implementation.FullName, StringComparer.Ordinal)
            .Select(entry => $"{entry.Implementation.FullName} must be registered for {entry.Contract.FullName} in module services.")
            .ToArray();
        if (missing.Length > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, missing));
        }
    }
}
