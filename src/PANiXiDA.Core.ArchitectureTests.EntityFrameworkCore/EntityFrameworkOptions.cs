using PANiXiDA.Core.ArchitectureTests.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Schema;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore;

/// <summary>Configures the services and relational metadata used by the generated tests.</summary>
public sealed class EntityFrameworkOptions : DependencyInjectionOptions
{
    /// <summary>Returns an optional alternative CLR name for an aggregate mapped to a separate write entity.</summary>
    public Func<Type, string?> AlternateEntityName { get; set; } = _ => null;

    /// <summary>Determines which columns to ignore by EF provider name and store column name.</summary>
    public Func<string?, string, bool> IgnoreColumn { get; set; } = ProviderColumns.IsSystemColumn;
}
