namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Schema;

internal static class ProviderColumns
{
    private const string PostgreSql = "Npgsql.EntityFrameworkCore.PostgreSQL";

    internal static bool IsSystemColumn(string? provider, string name)
    {
        return provider == PostgreSql && name is "tableoid" or "xmin" or "cmin" or "xmax" or "cmax" or "ctid";
    }
}
