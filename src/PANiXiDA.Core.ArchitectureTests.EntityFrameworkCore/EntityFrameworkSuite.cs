using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Aggregates;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Schema;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Validation;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore;

/// <summary>Checks the registered services and EF models of the discovered production modules.</summary>
public sealed class EntityFrameworkSuite
{
    private readonly PersistenceModule[] _modules;
    private readonly EntityFrameworkOptions _options;
    private readonly Lazy<WritePersistence[]> _writes;

    internal EntityFrameworkSuite(PersistenceModule[] modules, EntityFrameworkOptions options)
    {
        _modules = modules;
        _options = options;
        _writes = new Lazy<WritePersistence[]>(() => [.. modules.SelectMany(module => WritePersistence.Discover(module, options))]);
    }

    /// <summary>Loads module assemblies using the source root and profile of the architecture test project.</summary>
    public static EntityFrameworkSuite Discover(string testDirectory, EntityFrameworkOptions options, string root = "", string profile = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(testDirectory);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(profile);
        var modules = RuntimeModule.Discover(testDirectory, root, profile);
        var configured = (EntityFrameworkOptions)options.WithHostSettings(modules[0].Projects);
        return new EntityFrameworkSuite(PersistenceModule.Discover(modules), configured);
    }

    /// <summary>Requires exactly one registered repository per aggregate in the write feature root.</summary>
    public void ValidateAggregateRepositories()
    {
        RequireAggregates();
        Validate(_writes.Value.SelectMany(write => write.RepositoryViolations()));
    }

    /// <summary>Requires both an explicit declaration and a mapped entity in a module write model.</summary>
    public void ValidateAggregateConfigurations()
    {
        RequireAggregates();
        Validate(_writes.Value.SelectMany(write => write.ConfigurationViolations()));
    }

    /// <summary>Checks registrations of all concrete module database contexts without resolving them.</summary>
    public void ValidateDatabaseContexts()
    {
        if (!_modules.Any(module => PersistenceTypes.Contexts(module).Length > 0))
        {
            throw new InvalidOperationException("No database contexts discovered in production modules.");
        }

        Validate(ContextRegistrations.Check);
    }

    /// <summary>Checks read persistence for each aggregate and requires at least one aggregate across the modules.</summary>
    public void ValidateAggregateReadPersistence()
    {
        RequireAggregates();
        Validate(AggregateReadPersistence.Check);
    }

    /// <summary>Checks the public static default sorting values of concrete read model sortings in complete modules.</summary>
    public void ValidateDefaultSorting()
    {
        Validate(_modules.Where(module => module.IsComplete)
            .SelectMany(module => ReadModelSorting.Violations(module.Infrastructure.GetTypes())));
    }

    /// <summary>Compares relational store metadata within each module without connecting to a database.</summary>
    public void ValidateReadDatabaseSchema()
    {
        Validate(ReadDatabaseSchema.Check);
    }

    private void Validate(Func<PersistenceModule, EntityFrameworkOptions, IEnumerable<string>> check)
    {
        Validate(_modules.SelectMany(module => check(module, _options)));
    }

    private void RequireAggregates()
    {
        if (!_modules.Any(module => module.Aggregates.Length > 0))
        {
            throw new InvalidOperationException("No aggregate roots discovered in production modules.");
        }
    }

    private static void Validate(IEnumerable<string> messages)
    {
        var violations = messages.ToArray();
        if (violations.Length > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, violations));
        }
    }
}
