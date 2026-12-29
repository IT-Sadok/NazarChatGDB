using System.Data;
using ChatGDB.Services;
using Xunit;

namespace ChatGDB.Tests;

public sealed class SqlServerSchemaConstraintsTests
{
    [Fact]
    public async Task MapsCompositeKeysAndForeignKeyColumnsInOrder()
    {
        var keys = Table(5);
        keys.Rows.Add("dbo", "Parent", "PK_Parent", "PK", "TenantId");
        keys.Rows.Add("dbo", "Parent", "PK_Parent", "PK", "Id");
        keys.Rows.Add("dbo", "Parent", "UQ_Parent", "UQ", "Name");
        var foreignKeys = Table(7);
        foreignKeys.Rows.Add("FK_Child_Parent", "dbo", "Child", "dbo", "Parent", "TenantId", "TenantId");
        foreignKeys.Rows.Add("FK_Child_Parent", "dbo", "Child", "dbo", "Parent", "ParentId", "Id");
        using var reader = new DataTableReader([keys, foreignKeys]);

        var result = await new SqlServerSchemaConstraints().ReadResultsAsync(reader, default);

        var tableKeys = result.Keys[("dbo", "Parent")];
        Assert.Equal(new[] { "TenantId", "Id" }, Assert.Single(tableKeys, key => key.IsPrimary).Columns);
        Assert.Equal("Name", Assert.Single(Assert.Single(tableKeys, key => !key.IsPrimary).Columns));
        var relationship = Assert.Single(result.Relationships);
        Assert.Equal("Child", relationship.Table);
        Assert.Equal("Parent", relationship.ReferencedTable);
        Assert.Equal(new[] { "TenantId", "ParentId" }, relationship.Columns.Select(column => column.Column));
        Assert.Equal(new[] { "TenantId", "Id" }, relationship.Columns.Select(column => column.ReferencedColumn));
    }

    private static DataTable Table(int columns)
    {
        var table = new DataTable();
        for (var index = 0; index < columns; index++) table.Columns.Add($"c{index}", typeof(string));
        return table;
    }
}
