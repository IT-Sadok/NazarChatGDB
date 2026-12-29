using ChatGDB.Contracts;
using ChatGDB.Models;
using ChatGDB.Services;
using Xunit;

namespace ChatGDB.Tests;

public sealed class SqlValidationServiceTests
{
    private readonly TestDataSources sources = new();
    private readonly Guid projectId = Guid.NewGuid();
    private readonly DataSource source;

    public SqlValidationServiceTests()
    {
        source = new DataSource(projectId, "test", DatabaseProvider.SqlServer, "not-a-usable-connection-string");
        sources.Items.Add(source);
    }

    [Theory]
    [InlineData("SELECT * FROM dbo.Products", "GENERATE_ONLY", "READ", "DENY")]
    [InlineData("SELECT * FROM dbo.Products", "READ_ONLY", "READ", "ALLOW")]
    [InlineData("SELECT * FROM dbo.Products", "READ_WRITE", "READ", "ALLOW")]
    [InlineData("INSERT INTO dbo.Products (Name) VALUES ('x')", "READ_ONLY", "INSERT", "DENY")]
    [InlineData("INSERT INTO dbo.Products (Name) VALUES ('x')", "READ_WRITE", "INSERT", "ALLOW")]
    [InlineData("UPDATE dbo.Products SET Name = 'x'", "READ_ONLY", "UPDATE", "DENY")]
    [InlineData("UPDATE dbo.Products SET Name = 'x'", "READ_WRITE", "UPDATE", "ALLOW")]
    [InlineData("DELETE FROM dbo.Products", "READ_ONLY", "DELETE", "DENY")]
    [InlineData("DELETE FROM dbo.Products", "READ_WRITE", "DELETE", "CONFIRMATION_REQUIRED")]
    [InlineData("DROP TABLE dbo.Products", "READ_ONLY", "DROP", "DENY")]
    [InlineData("DROP TABLE dbo.Products", "READ_WRITE", "DROP", "CONFIRMATION_REQUIRED")]
    [InlineData("ALTER TABLE dbo.Products ADD Price int", "READ_WRITE", "ALTER", "CONFIRMATION_REQUIRED")]
    [InlineData("ALTER TABLE dbo.Products ADD Price int", "READ_ONLY", "ALTER", "DENY")]
    [InlineData("EXEC dbo.Recalculate", "READ_WRITE", "EXECUTE", "CONFIRMATION_REQUIRED")]
    [InlineData("EXEC dbo.Recalculate", "READ_ONLY", "EXECUTE", "DENY")]
    [InlineData("CREATE TABLE dbo.NewTable (Id int)", "READ_WRITE", "UNSUPPORTED", "DENY")]
    [InlineData("SELECT 1; DELETE FROM dbo.Products", "READ_WRITE", "UNSUPPORTED", "DENY")]
    [InlineData("SELECT * INTO dbo.Copy FROM dbo.Products", "READ_ONLY", "UNSUPPORTED", "DENY")]
    [InlineData("SELECT NEXT VALUE FOR dbo.OrderSequence", "READ_ONLY", "UNSUPPORTED", "DENY")]
    public async Task EvaluatesOperationAndModeWithAnUnavailableObjectCheck(
        string sql, string mode, string expectedOperation, string expectedDecision)
    {
        var result = await new SqlValidationService(sources, new UncheckedSqlObjects()).ValidateAsync(
            projectId, source.Id, new SqlValidationRequest(sql, mode), default);

        Assert.Equal(SqlValidationStatus.Success, result.Status);
        var response = Assert.IsType<SqlValidationResponse>(result.Response);
        Assert.True(response.SyntaxValid);
        Assert.True(response.IsAdvisory);
        Assert.Equal(expectedOperation, response.Operation);
        Assert.Equal(expectedDecision, response.Decision);
        Assert.Empty(response.Diagnostics);
    }

    [Fact]
    public async Task InvalidSqlReturnsDiagnosticAndIsNeverAllowed()
    {
        var result = await new SqlValidationService(sources, new UncheckedSqlObjects()).ValidateAsync(
            projectId, source.Id, new SqlValidationRequest("SELEC * FROM dbo.Products", "READ_WRITE"), default);

        Assert.Equal(SqlValidationStatus.Success, result.Status);
        var response = Assert.IsType<SqlValidationResponse>(result.Response);
        Assert.False(response.SyntaxValid);
        Assert.Equal("DENY", response.Decision);
        Assert.Equal("SYNTAX_ERROR", response.Reason);
        Assert.NotEmpty(response.Diagnostics);
    }

    [Theory]
    [InlineData(null, "READ_ONLY")]
    [InlineData(" ", "READ_ONLY")]
    [InlineData("SELECT 1", null)]
    [InlineData("SELECT 1", "read_only")]
    [InlineData("SELECT 1", "ADMIN")]
    public async Task MissingSqlOrUnknownModeIsInvalidRequest(string? sql, string? mode)
    {
        var result = await new SqlValidationService(sources, new UncheckedSqlObjects()).ValidateAsync(
            projectId, source.Id, new SqlValidationRequest(sql, mode), default);
        Assert.Equal(SqlValidationStatus.InvalidRequest, result.Status);
        Assert.Null(result.Response);
    }

    [Fact]
    public async Task SourceInAnotherProjectIsNotFound()
    {
        var result = await new SqlValidationService(sources, new UncheckedSqlObjects()).ValidateAsync(
            Guid.NewGuid(), source.Id, new SqlValidationRequest("SELECT 1", "READ_ONLY"), default);
        Assert.Equal(SqlValidationStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task ExcessivelyLongSqlIsRejectedBeforeParsing()
    {
        var result = await new SqlValidationService(sources, new UncheckedSqlObjects()).ValidateAsync(
            projectId, source.Id, new SqlValidationRequest(new string('x', 100_001), "READ_ONLY"), default);
        Assert.Equal(SqlValidationStatus.InvalidRequest, result.Status);
    }

    [Fact]
    public async Task ReportsWhenObjectsWereNotChecked()
    {
        var result = await new SqlValidationService(sources, new UncheckedSqlObjects()).ValidateAsync(
            projectId, source.Id, new SqlValidationRequest("SELECT * FROM dbo.TableThatMayNotExist", "READ_ONLY"), default);
        Assert.True(result.Response!.SyntaxValid);
        Assert.Equal("ALLOW", result.Response.Decision);
        Assert.True(result.Response.IsAdvisory);
        Assert.Contains("Database objects and runtime effects were not checked.", result.Response.Warnings);
    }

    [Fact]
    public void UnknownModeCannotBeTreatedAsReadWrite()
    {
        var (decision, reason) = SqlValidationPolicy.Evaluate(SqlOperation.Update, "ADMIN");
        Assert.Equal("DENY", decision);
        Assert.Equal("INVALID_MODE", reason);
    }

    [Theory]
    [InlineData("EXEC dbo.Recalculate", "READ_WRITE", "CONFIRMATION_REQUIRED", "not inspected")]
    [InlineData("EXEC dbo.Recalculate", "READ_ONLY", "DENY", "not inspected")]
    [InlineData("EXEC ('SELECT 1')", "READ_WRITE", "CONFIRMATION_REQUIRED", "dynamic SQL")]
    [InlineData("EXEC sp_executesql N'SELECT 1'", "READ_WRITE", "CONFIRMATION_REQUIRED", "dynamic SQL")]
    [InlineData("INSERT INTO dbo.Products (Name) VALUES ('x')", "READ_WRITE", "ALLOW", "triggers or cascading changes")]
    [InlineData("UPDATE dbo.Products SET Name = 'x'", "READ_WRITE", "ALLOW", "triggers or cascading changes")]
    [InlineData("DELETE FROM dbo.Products", "READ_WRITE", "CONFIRMATION_REQUIRED", "triggers or cascading changes")]
    [InlineData("DROP TABLE dbo.Products", "READ_WRITE", "CONFIRMATION_REQUIRED", "dependent objects or fire DDL triggers")]
    [InlineData("ALTER TABLE dbo.Products ADD Price int", "READ_WRITE", "CONFIRMATION_REQUIRED", "dependent objects or fire DDL triggers")]
    public async Task ClassifiedSqlWarnsAboutUncheckedEffects(string sql, string mode, string expectedDecision, string expectedWarning)
    {
        var result = await new SqlValidationService(sources, new UncheckedSqlObjects()).ValidateAsync(
            projectId, source.Id, new SqlValidationRequest(sql, mode), default);
        var response = Assert.IsType<SqlValidationResponse>(result.Response);

        Assert.True(response.IsAdvisory);
        Assert.Equal(expectedDecision, response.Decision);
        Assert.Contains(response.Warnings, warning => warning.Contains(expectedWarning, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("INSERT INTO dbo.Products EXEC dbo.LoadProducts")]
    [InlineData("SELECT 1; SELECT 2")]
    public async Task UnsupportedSqlExplainsThatParsingDoesNotAssessItsEffects(string sql)
    {
        var result = await new SqlValidationService(sources, new UncheckedSqlObjects()).ValidateAsync(
            projectId, source.Id, new SqlValidationRequest(sql, "READ_WRITE"), default);
        var response = Assert.IsType<SqlValidationResponse>(result.Response);

        Assert.True(response.SyntaxValid);
        Assert.Equal("UNSUPPORTED", response.Operation);
        Assert.Equal("DENY", response.Decision);
        Assert.Equal("UNSUPPORTED_SQL", response.Reason);
        Assert.Contains(response.Warnings, warning => warning.Contains("its effects were not checked", StringComparison.Ordinal));
    }
}
