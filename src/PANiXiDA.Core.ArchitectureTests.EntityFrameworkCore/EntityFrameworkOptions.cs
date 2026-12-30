using PANiXiDA.Core.ArchitectureTests.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Schema;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore;

/// <summary>Configures the services and relational metadata used by the generated tests.</summary>
public sealed class EntityFrameworkOptions : DependencyInjectionOptions
{
    /// <summary>Requires nonempty defaults on declared read model sortings unless explicitly disabled.</summary>
    public bool RequireDefaultSorting { get; set; } = true;

    /// <summary>Returns an alternate CLR name for inline write mappings and model membership.
    /// A dedicated configuration must still target the aggregate type itself.</summary>
    public Func<Type, string?> AlternateInlineEntityName { get; set; } = _ => null;

    /// <summary>Determines which columns to ignore by EF provider name and store column name.</summary>
    public Func<string?, string, bool> IgnoreColumn { get; set; } = ProviderColumns.IsSystemColumn;
}
