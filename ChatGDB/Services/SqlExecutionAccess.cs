using System.Security.Claims;

namespace ChatGDB.Services;

internal sealed record SqlExecutionAccessRequest(
    ClaimsPrincipal User, Guid ProjectId, Guid DataSourceId, Guid ChatId, string Sql, SqlOperation Operation);

internal interface ISqlExecutionAccess
{
    Task<bool> IsAllowedAsync(SqlExecutionAccessRequest request, CancellationToken cancellationToken);
}

internal sealed class DenySqlExecutionAccess : ISqlExecutionAccess
{
    public Task<bool> IsAllowedAsync(SqlExecutionAccessRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(false);
    }
}
