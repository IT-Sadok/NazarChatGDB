using ChatGDB.Services;
using ChatGDB.Contracts;
using ChatGDB.Endpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using Xunit;

namespace ChatGDB.IntegrationTests;

public sealed class SqlServerSchemaReaderIntegrationTests
{
    [Fact]
    public async Task ExecutesReadAndReturnsColumnsInOrderFromSqlServer()
    {
        var result = await SqlServerQueryExecutor.ExecuteAsync(ConnectionString(),
            "SELECT DB_NAME() AS Value, CAST(NULL AS int) AS Value, 42 AS Answer", default);

        var resultSet = Assert.Single(result.ResultSets);
        Assert.Equal(new[] { "Value", "Value", "Answer" }, resultSet.Columns.Select(column => column.Name));
        Assert.Equal(new[] { "nvarchar", "int", "int" }, resultSet.Columns.Select(column => column.DataType));
        Assert.Equal(new object?[] { "ChatGDB_SchemaIntegration", null, 42 }, Assert.Single(resultSet.Rows));
        Assert.Null(result.RowsAffected);
        Assert.False(result.IsTruncated);
    }

    [Fact]
    public async Task ReadsColumnsCompositeKeysAndForeignKeysFromSqlServer()
    {
        var schema = await new SqlServerSchemaReader().ReadAsync(ConnectionString(), default);

        Assert.Equal(2, schema.Tables.Count);
        var parent = Assert.Single(schema.Tables, table => table.Schema == "dbo" && table.Name == "IntegrationParents");
        var child = Assert.Single(schema.Tables, table => table.Schema == "dbo" && table.Name == "IntegrationChildren");
        var price = Assert.Single(parent.Columns, column => column.Name == "Price");
        Assert.Equal("decimal", price.DataType);
        Assert.True(price.IsNullable);
        Assert.Equal(10, price.Precision);
        Assert.Equal(2, price.Scale);
        var code = Assert.Single(parent.Columns, column => column.Name == "Code");
        Assert.Equal("nvarchar", code.DataType);
        Assert.Equal(120, code.MaxLengthBytes);
        Assert.False(code.IsNullable);
        Assert.Equal(new[] { "TenantId", "Id" }, Assert.Single(parent.Keys, key => key.IsPrimary).Columns);
        Assert.Equal("Code", Assert.Single(Assert.Single(parent.Keys, key => !key.IsPrimary).Columns));
        Assert.Equal("Id", Assert.Single(Assert.Single(child.Keys, key => key.IsPrimary).Columns));
        var relationship = Assert.Single(schema.Relationships);
        Assert.Equal("FK_IntegrationChildren_Parents", relationship.Name);
        Assert.Equal("IntegrationChildren", relationship.Table);
        Assert.Equal("IntegrationParents", relationship.ReferencedTable);
        Assert.Equal(new[] { "TenantId", "ParentId" }, relationship.Columns.Select(column => column.Column));
        Assert.Equal(new[] { "TenantId", "Id" }, relationship.Columns.Select(column => column.ReferencedColumn));
    }

    [Fact]
    public async Task SqlServerFailureUsesStandardErrorWithoutDatabaseDetails()
    {
        await using var connection = new SqlConnection(ConnectionString());
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT * FROM dbo.IntentionallyMissingIntegrationTable", connection);
        var exception = await Assert.ThrowsAsync<SqlException>(async () => await command.ExecuteReaderAsync());
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var handler = new DatabaseExceptionHandler(NullLogger<DatabaseExceptionHandler>.Instance);

        Assert.True(await handler.TryHandleAsync(context, exception, default));
        Assert.Equal(500, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        var error = await JsonSerializer.DeserializeAsync<ApiError>(context.Response.Body, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(error);
        Assert.Equal("DATABASE_ERROR", error.Code);
        Assert.DoesNotContain("IntentionallyMissingIntegrationTable", error.Message);
    }

    private static string ConnectionString()
    {
        var connectionString = Environment.GetEnvironmentVariable("CHATGDB_SCHEMA_TEST_CONNECTION")
            ?? throw new InvalidOperationException("Set CHATGDB_SCHEMA_TEST_CONNECTION to the isolated ChatGDB_SchemaIntegration database.");
        var connection = new SqlConnectionStringBuilder(connectionString);
        if (!string.Equals(connection.InitialCatalog, "ChatGDB_SchemaIntegration", StringComparison.Ordinal))
            throw new InvalidOperationException("Integration tests require the isolated ChatGDB_SchemaIntegration database.");
        return connectionString;
    }
}
