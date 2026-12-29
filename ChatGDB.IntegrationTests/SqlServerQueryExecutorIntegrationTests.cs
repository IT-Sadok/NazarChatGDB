using ChatGDB.Services;
using Microsoft.Data.SqlClient;
using Xunit;

namespace ChatGDB.IntegrationTests;

public sealed class SqlServerQueryExecutorIntegrationTests
{
    [Fact]
    public async Task ReadsCustomerColumnsFromDemoShop()
    {
        var result = await SqlServerQueryExecutor.ExecuteAsync(ConnectionString(),
            "SELECT Id, Name FROM dbo.Customers ORDER BY Id", default);

        var resultSet = Assert.Single(result.ResultSets);
        Assert.Equal(new[] { "Id", "Name" }, resultSet.Columns.Select(column => column.Name));
        Assert.Equal(new[] { "int", "nvarchar" }, resultSet.Columns.Select(column => column.DataType));
        Assert.NotEmpty(resultSet.Rows);
        Assert.All(resultSet.Rows, row =>
        {
            Assert.IsType<int>(row[0]);
            Assert.IsType<string>(row[1]);
        });
        Assert.Null(result.RowsAffected);
        Assert.False(result.IsTruncated);
    }

    [Fact]
    public async Task TruncatesLargeSqlServerResultAtTheConfiguredRowLimit()
    {
        var result = await SqlServerQueryExecutor.ExecuteAsync(ConnectionString(),
            "SELECT TOP (1001) CAST(1 AS int) AS Value FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b", default);

        var resultSet = Assert.Single(result.ResultSets);
        Assert.Equal(1000, resultSet.Rows.Count);
        Assert.All(resultSet.Rows, row => Assert.Equal(1, Assert.Single(row)));
        Assert.True(result.IsTruncated);
    }

    private static string ConnectionString()
    {
        var connectionString = Environment.GetEnvironmentVariable("CHATGDB_OBJECT_TEST_CONNECTION")
            ?? throw new InvalidOperationException("Set CHATGDB_OBJECT_TEST_CONNECTION to the isolated ChatGDB_DemoShop database.");
        if (new SqlConnectionStringBuilder(connectionString).InitialCatalog != "ChatGDB_DemoShop")
            throw new InvalidOperationException("Execution integration tests require the isolated ChatGDB_DemoShop database.");
        return connectionString;
    }
}
