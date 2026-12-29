using System.Data;
using ChatGDB.Services;
using Xunit;

namespace ChatGDB.Tests;

public sealed class SqlServerQueryExecutorTests
{
    [Theory]
    [InlineData("SELEC * FROM dbo.Products;")]
    [InlineData("SELECT 1; SELECT 2")]
    [InlineData("SELECT 1 INTO dbo.Copy")]
    public async Task RejectsSqlOutsideExecutionScopeBeforeOpeningConnection(string sql)
    {
        var error = await Assert.ThrowsAsync<ArgumentException>(() => SqlServerQueryExecutor.ExecuteAsync(
            "not a connection string", sql, default));

        Assert.Equal("sql", error.ParamName);
    }

    [Theory]
    [InlineData("DELETE FROM dbo.Products")]
    [InlineData("DROP TABLE dbo.Products")]
    [InlineData("ALTER TABLE dbo.Products ADD Price int")]
    [InlineData("EXEC dbo.Recalculate")]
    public async Task ClassifiedStatementsReachConnectionSetup(string sql)
    {
        var error = await Assert.ThrowsAsync<ArgumentException>(() => SqlServerQueryExecutor.ExecuteAsync(
            "not a connection string", sql, default));

        Assert.NotEqual("sql", error.ParamName);
    }

    [Fact]
    public async Task AlreadyCancelledExecutionDoesNotOpenConnection()
    {
        var cancellationToken = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => SqlServerQueryExecutor.ExecuteAsync(
            "not a connection string", "SELECT 1", cancellationToken));
    }

    [Fact]
    public async Task PreservesColumnOrderNullsAndEmptyResultSets()
    {
        using var rows = new DataTable();
        rows.Columns.Add("Id", typeof(int));
        rows.Columns.Add("Name", typeof(string));
        rows.Rows.Add(42, DBNull.Value);
        using var empty = CreateNumberTable(0);
        await using var reader = new DataTableReader([rows, empty]);

        var result = await SqlServerQueryExecutor.ReadResultAsync(reader, default);

        Assert.Collection(result.ResultSets, first =>
        {
            Assert.Equal(new[] { "Id", "Name" }, first.Columns.Select(column => column.Name));
            Assert.Equal(new object?[] { 42, null }, Assert.Single(first.Rows));
        }, second =>
        {
            Assert.Equal("Value", Assert.Single(second.Columns).Name);
            Assert.Empty(second.Rows);
        });
        Assert.Equal(0, result.RowsAffected);
        Assert.False(result.IsTruncated);
        Assert.True(reader.IsClosed);
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    public async Task RowLimitAppliesAcrossResultSetsAndReportsActualTruncation(int secondSetSize, bool isTruncated)
    {
        using var first = CreateNumberTable(998);
        using var second = CreateNumberTable(secondSetSize);
        await using var reader = new DataTableReader([first, second]);

        var result = await SqlServerQueryExecutor.ReadResultAsync(reader, default);

        Assert.Equal(isTruncated, result.IsTruncated);
        Assert.Equal(998, result.ResultSets[0].Rows.Count);
        Assert.Equal(2, result.ResultSets[1].Rows.Count);
    }

    [Theory]
    [InlineData(16, false)]
    [InlineData(17, true)]
    public async Task LimitsResultSetsEvenWhenTheyHaveNoRows(int resultSetCount, bool isTruncated)
    {
        using var table = CreateNumberTable(0);
        await using var reader = new DataTableReader(Enumerable.Repeat(table, resultSetCount).ToArray());

        var result = await SqlServerQueryExecutor.ReadResultAsync(reader, default);

        Assert.Equal(isTruncated, result.IsTruncated);
        Assert.Equal(16, result.ResultSets.Count);
        Assert.All(result.ResultSets, resultSet => Assert.Empty(resultSet.Rows));
    }

    private static DataTable CreateNumberTable(int rowCount)
    {
        var table = new DataTable();
        table.Columns.Add("Value", typeof(int));
        for (var value = 0; value < rowCount; value++) table.Rows.Add(value);
        return table;
    }
}
