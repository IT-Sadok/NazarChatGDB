using ChatGDB.Contracts;
using ChatGDB.Models;
using ChatGDB.Services;
using Microsoft.SqlServer.TransactSql.ScriptDom;
using Xunit;

namespace ChatGDB.Tests;

internal sealed class UncheckedSqlObjects : ISqlObjectChecker
{
    public Task<SqlObjectCheckResult> CheckAsync(DataSource source, TSqlScript script, string sql, CancellationToken cancellationToken) =>
        Task.FromResult(new SqlObjectCheckResult("NOT_CHECKED", "Database objects and runtime effects were not checked."));
}

public sealed class SqlObjectCheckTests
{
    [Theory]
    [InlineData("CHECKED", null, "ALLOW", "ALLOWED")]
    [InlineData("INVALID", "Invalid object name 'dbo.Missing'.", "DENY", "OBJECT_NOT_FOUND")]
    [InlineData("NOT_CHECKED", "Cannot check this query.", "ALLOW", "ALLOWED")]
    public async Task IncludesObjectCheckInAdvisoryResponse(string status, string? message, string decision, string reason)
    {
        var sources = new TestDataSources();
        var source = new DataSource(Guid.NewGuid(), "test", DatabaseProvider.SqlServer, "unused");
        sources.Items.Add(source);
        var service = new SqlValidationService(sources, new FakeChecker(new(status, message)));

        var response = (await service.ValidateAsync(source.ProjectId, source.Id,
            new("SELECT Name FROM dbo.Products", "READ_ONLY"), default)).Response!;

        Assert.Equal(status, response.ObjectCheck);
        Assert.Equal(decision, response.Decision);
        if (status == "INVALID")
        {
            Assert.Equal(reason, response.Reason);
            Assert.Equal(message, Assert.Single(response.Diagnostics).Message);
        }
        if (status == "NOT_CHECKED") Assert.Contains(message!, response.Warnings);
        Assert.True(response.IsAdvisory);
    }

    private sealed class FakeChecker(SqlObjectCheckResult result) : ISqlObjectChecker
    {
        public Task<SqlObjectCheckResult> CheckAsync(DataSource source, TSqlScript script, string sql, CancellationToken cancellationToken) =>
            Task.FromResult(result);
    }
}
