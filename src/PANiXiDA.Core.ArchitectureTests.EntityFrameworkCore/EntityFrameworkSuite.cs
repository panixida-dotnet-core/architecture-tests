using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Aggregates;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Schema;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore;

/// <summary>Checks the registered services and EF models of the discovered production modules.</summary>
public sealed class EntityFrameworkSuite
{
    private readonly PersistenceModule[] _modules;
    private readonly EntityFrameworkOptions _options;

    internal EntityFrameworkSuite(PersistenceModule[] modules, EntityFrameworkOptions options)
    {
        _modules = modules;
        _options = options;
    }

    /// <summary>Loads module assemblies using the source root and profile of the architecture test project.</summary>
    public static EntityFrameworkSuite Discover(string testDirectory, EntityFrameworkOptions options, string root = "", string profile = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(testDirectory);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(profile);
        return new EntityFrameworkSuite(PersistenceModule.Discover(testDirectory, root, profile), options);
    }

    /// <summary>Checks read persistence for each aggregate and requires at least one aggregate across the modules.</summary>
    public void ValidateAggregateReadPersistence()
    {
        if (!_modules.Any(module => module.Aggregates.Length > 0))
        {
            throw new InvalidOperationException("No aggregate roots discovered in production modules.");
        }

        Validate(AggregateReadPersistence.Check);
    }

    /// <summary>Compares relational store metadata within each module without connecting to a database.</summary>
    public void ValidateReadDatabaseSchema()
    {
        Validate(ReadDatabaseSchema.Check);
    }

    private void Validate(Func<PersistenceModule, EntityFrameworkOptions, IEnumerable<string>> check)
    {
        var violations = _modules.SelectMany(module => check(module, _options)).ToArray();
        if (violations.Length > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, violations));
        }
    }
}
