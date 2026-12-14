using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Schema;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Schema;

public sealed class ProviderColumnsTests
{
    [Theory(DisplayName = "Only Npgsql treats PostgreSQL system column names as reserved")]
    [InlineData("tableoid")]
    [InlineData("xmin")]
    [InlineData("cmin")]
    [InlineData("xmax")]
    [InlineData("cmax")]
    [InlineData("ctid")]
    public void IsSystemColumn_WithReservedName_RequiresPostgreSql(string column)
    {
        ProviderColumns.IsSystemColumn("Npgsql.EntityFrameworkCore.PostgreSQL", column).ShouldBeTrue();
        ProviderColumns.IsSystemColumn("Microsoft.EntityFrameworkCore.Sqlite", column).ShouldBeFalse();
        ProviderColumns.IsSystemColumn(null, column).ShouldBeFalse();
    }

    [Fact(DisplayName = "Regular columns on PostgreSQL remain part of the comparison")]
    public void IsSystemColumn_WithRegularName_ReturnsFalse()
    {
        ProviderColumns.IsSystemColumn("Npgsql.EntityFrameworkCore.PostgreSQL", "version").ShouldBeFalse();
    }
}
