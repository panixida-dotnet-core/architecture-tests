using Microsoft.EntityFrameworkCore.Metadata;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Schema;

internal sealed record StoreTable(ITable Table, string Context, string? Provider)
{
    internal (string? Schema, string Name) Key => (Table.Schema, Table.Name);

    internal string Name => $"{Table.Schema}.{Table.Name}";

    internal IEnumerable<string> Compare(StoreTable write, Func<string?, string, bool> ignore)
    {
        var expectedColumns = write.Columns(ignore);
        var actualColumns = Columns(ignore);
        foreach (var name in expectedColumns.Keys.Union(actualColumns.Keys).Order(StringComparer.Ordinal))
        {
            if (!expectedColumns.TryGetValue(name, out var expected))
            {
                yield return $"{Name}.{name}: read model maps a column absent from the write table.";
            }
            else if (!actualColumns.TryGetValue(name, out var actual))
            {
                yield return $"{Name}.{name}: read model is missing a persisted column.";
            }
            else
            {
                if (actual.ProviderClrType != expected.ProviderClrType || actual.IsNullable != expected.IsNullable)
                {
                    yield return $"{Name}.{name}: expected {Describe(expected)}, read model has {Describe(actual)}.";
                }

                if (actual.PropertyMappings.Any(mapping => mapping.Property.IsShadowProperty()))
                {
                    yield return $"{Name}.{name}: read column must be represented by a CLR property.";
                }
            }
        }
    }

    private Dictionary<string, IColumn> Columns(Func<string?, string, bool> ignore)
    {
        return Table.Columns.Where(column => !ignore(Provider, column.Name)).ToDictionary(column => column.Name);
    }

    private static string Describe(IColumn column)
    {
        return $"{column.ProviderClrType.Name}, nullable={column.IsNullable}";
    }
}
