using System.Security.Claims;
using ChatGDB.Contracts;
using ChatGDB.Models;
using ChatGDB.Services;
using Microsoft.AspNetCore.DataProtection;
using Xunit;

namespace ChatGDB.Tests;

public sealed class SqlExecutionAccessTests
{
    private readonly TestDataSources sources = new();
    private readonly EphemeralDataProtectionProvider protection = new();
    private readonly FakeRunner runner = new();
    private readonly ClaimsPrincipal user = new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "user-1")], "test"));
    private readonly Guid projectId = Guid.NewGuid();
    private readonly Guid chatId = Guid.NewGuid();

    [Fact]
    public async Task DefaultAccessDeniesWithoutExecuting()
    {
        var source = AddSource();
        var service = new SqlExecutionService(sources, protection, new DenySqlExecutionAccess(), runner);

        var result = await service.ExecuteAsync(user, projectId, source.Id, chatId, "SELECT 1", default);

        Assert.Equal(SqlExecutionStatus.Forbidden, result.Status);
        Assert.Null(result.Result);
        Assert.False(runner.Called);
    }

    [Fact]
    public async Task UnauthenticatedUserCannotReachAccessProviderOrRunner()
    {
        var access = new FakeAccess(true);
        var service = new SqlExecutionService(sources, protection, access, runner);

        var result = await service.ExecuteAsync(new ClaimsPrincipal(), projectId, Guid.NewGuid(), chatId, "SELECT 1", default);

        Assert.Equal(SqlExecutionStatus.Forbidden, result.Status);
        Assert.Null(access.Request);
        Assert.False(runner.Called);
    }

    [Fact]
    public async Task AuthorizedExecutionPassesExactContextBeforeCallingRunner()
    {
        var source = AddSource();
        var access = new FakeAccess(true);
        var service = new SqlExecutionService(sources, protection, access, runner);
        const string sql = "UPDATE dbo.Products SET Name = 'test'";

        var result = await service.ExecuteAsync(user, projectId, source.Id, chatId, sql, default);

        Assert.Equal(SqlExecutionStatus.Success, result.Status);
        var request = Assert.IsType<SqlExecutionAccessRequest>(access.Request);
        Assert.Same(user, request.User);
        Assert.Equal(projectId, request.ProjectId);
        Assert.Equal(source.Id, request.DataSourceId);
        Assert.Equal(chatId, request.ChatId);
        Assert.Equal(sql, request.Sql);
        Assert.Equal(SqlOperation.Update, request.Operation);
        Assert.True(runner.Called);
        Assert.Equal("test connection", runner.ConnectionString);
        Assert.Equal(sql, runner.Sql);
    }

    [Theory]
    [InlineData("SELECT 1; SELECT 2")]
    [InlineData("SELEC * FROM dbo.Products;")]
    public async Task UnsupportedSqlCannotReachAccessProviderOrRunner(string sql)
    {
        var access = new FakeAccess(true);
        var service = new SqlExecutionService(sources, protection, access, runner);

        var result = await service.ExecuteAsync(user, projectId, Guid.NewGuid(), chatId, sql, default);

        Assert.Equal(SqlExecutionStatus.Unsupported, result.Status);
        Assert.Null(access.Request);
        Assert.False(runner.Called);
    }

    [Fact]
    public void BareProcedureInvocationIsClassifiedAsExecute()
    {
        var syntax = SqlServerSyntaxAnalyzer.Analyze("SELEC 1");

        Assert.NotNull(syntax.Script);
        Assert.Empty(syntax.Errors);
        Assert.Equal(SqlOperation.Execute, SqlServerOperationClassifier.Classify(syntax.Script));
    }

    [Theory]
    [InlineData("DELETE FROM dbo.Products", "Delete")]
    [InlineData("DROP TABLE dbo.Products", "Drop")]
    [InlineData("ALTER TABLE dbo.Products ADD Price int", "Alter")]
    [InlineData("EXEC dbo.Recalculate", "Execute")]
    public async Task ClassifiedStatementsReachAccessCheckAndRunnerWhenAllowed(string sql, string operation)
    {
        var source = AddSource();
        var access = new FakeAccess(true);
        var service = new SqlExecutionService(sources, protection, access, runner);

        var result = await service.ExecuteAsync(user, projectId, source.Id, chatId, sql, default);

        Assert.Equal(SqlExecutionStatus.Success, result.Status);
        Assert.Equal(operation, Assert.IsType<SqlExecutionAccessRequest>(access.Request).Operation.ToString());
        Assert.Equal(sql, runner.Sql);
    }

    [Theory]
    [InlineData("DELETE FROM dbo.Products")]
    [InlineData("DROP TABLE dbo.Products")]
    [InlineData("ALTER TABLE dbo.Products ADD Price int")]
    [InlineData("EXEC dbo.Recalculate")]
    public async Task DefaultAccessStillDeniesClassifiedStatements(string sql)
    {
        var source = AddSource();
        var service = new SqlExecutionService(sources, protection, new DenySqlExecutionAccess(), runner);

        var result = await service.ExecuteAsync(user, projectId, source.Id, chatId, sql, default);

        Assert.Equal(SqlExecutionStatus.Forbidden, result.Status);
        Assert.False(runner.Called);
    }

    [Fact]
    public async Task SourceFromAnotherProjectIsNotExecuted()
    {
        var source = AddSource();
        var service = new SqlExecutionService(sources, protection, new FakeAccess(true), runner);

        var result = await service.ExecuteAsync(user, Guid.NewGuid(), source.Id, chatId, "SELECT 1", default);

        Assert.Equal(SqlExecutionStatus.NotFound, result.Status);
        Assert.False(runner.Called);
    }

    private DataSource AddSource()
    {
        var encrypted = protection.CreateProtector("ChatGDB.DataSource.ConnectionString.v1").Protect("test connection");
        var source = new DataSource(projectId, "test", DatabaseProvider.SqlServer, encrypted);
        sources.Items.Add(source);
        return source;
    }

    private sealed class FakeAccess(bool allowed) : ISqlExecutionAccess
    {
        public SqlExecutionAccessRequest? Request { get; private set; }
        public Task<bool> IsAllowedAsync(SqlExecutionAccessRequest request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(allowed);
        }
    }

    private sealed class FakeRunner : ISqlExecutionRunner
    {
        public bool Called { get; private set; }
        public string? ConnectionString { get; private set; }
        public string? Sql { get; private set; }
        public Task<SqlExecutionResult> ExecuteAsync(string connectionString, string sql, CancellationToken cancellationToken)
        {
            Called = true;
            ConnectionString = connectionString;
            Sql = sql;
            return Task.FromResult(new SqlExecutionResult([], 0, false));
        }
    }
}
