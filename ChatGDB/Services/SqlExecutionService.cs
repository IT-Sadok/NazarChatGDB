using System.Security.Claims;
using ChatGDB.Contracts;
using ChatGDB.Models;
using ChatGDB.Repositories;
using Microsoft.AspNetCore.DataProtection;

namespace ChatGDB.Services;

internal enum SqlExecutionStatus { Success, Forbidden, NotFound, Unsupported }

internal sealed record SqlExecutionServiceResult(SqlExecutionStatus Status, SqlExecutionResult? Result = null);

internal interface ISqlExecutionRunner
{
    Task<SqlExecutionResult> ExecuteAsync(string connectionString, string sql, CancellationToken cancellationToken);
}

internal sealed class SqlExecutionRunner : ISqlExecutionRunner
{
    public Task<SqlExecutionResult> ExecuteAsync(string connectionString, string sql, CancellationToken cancellationToken) =>
        SqlServerQueryExecutor.ExecuteAsync(connectionString, sql, cancellationToken);
}

internal sealed class SqlExecutionService(
    IDataSourceRepository repository, IDataProtectionProvider protectionProvider,
    ISqlExecutionAccess access, ISqlExecutionRunner runner)
{
    internal async Task<SqlExecutionServiceResult> ExecuteAsync(
        ClaimsPrincipal user, Guid projectId, Guid dataSourceId, Guid chatId, string sql, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!user.Identities.Any(identity => identity.IsAuthenticated)) return new(SqlExecutionStatus.Forbidden);
        if (string.IsNullOrWhiteSpace(sql) || sql.Length > 100_000) return new(SqlExecutionStatus.Unsupported);

        var syntax = SqlServerSyntaxAnalyzer.Analyze(sql);
        if (syntax.Script is null) return new(SqlExecutionStatus.Unsupported);
        var operation = SqlServerOperationClassifier.Classify(syntax.Script);
        if (operation == SqlOperation.Unsupported)
            return new(SqlExecutionStatus.Unsupported);

        var request = new SqlExecutionAccessRequest(user, projectId, dataSourceId, chatId, sql, operation);
        if (!await access.IsAllowedAsync(request, cancellationToken)) return new(SqlExecutionStatus.Forbidden);

        var source = await repository.FindByIdAsync(projectId, dataSourceId, cancellationToken);
        if (source is null) return new(SqlExecutionStatus.NotFound);
        if (source.Provider != DatabaseProvider.SqlServer) return new(SqlExecutionStatus.Unsupported);

        var protector = protectionProvider.CreateProtector("ChatGDB.DataSource.ConnectionString.v1");
        var result = await runner.ExecuteAsync(protector.Unprotect(source.ProtectedConnectionString), sql, cancellationToken);
        return new(SqlExecutionStatus.Success, result);
    }
}
