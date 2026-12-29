using System.Data;
using ChatGDB.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace ChatGDB.Services;

public sealed record SqlObjectCheckResult(string Status, string? Message = null);

public interface ISqlObjectChecker
{
    Task<SqlObjectCheckResult> CheckAsync(DataSource source, TSqlScript script, string sql, CancellationToken cancellationToken);
}

public sealed class SqlServerObjectChecker(IDataProtectionProvider protectionProvider) : ISqlObjectChecker
{
    public async Task<SqlObjectCheckResult> CheckAsync(
        DataSource source, TSqlScript script, string sql, CancellationToken cancellationToken)
    {
        if (!IsSimpleSelect(script))
            return new("NOT_CHECKED", "Database objects were not checked: only simple SELECT statements are supported.");

        var protector = protectionProvider.CreateProtector("ChatGDB.DataSource.ConnectionString.v1");
        await using var connection = new SqlConnection(protector.Unprotect(source.ProtectedConnectionString));
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            "SELECT error_number, error_message FROM sys.dm_exec_describe_first_result_set(@sql, NULL, 0)", connection);
        command.Parameters.Add("@sql", SqlDbType.NVarChar, -1).Value = sql;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var foundResult = false;
        while (await reader.ReadAsync(cancellationToken))
        {
            foundResult = true;
            if (reader.IsDBNull(0)) continue;
            var number = reader.GetInt32(0);
            var message = reader.IsDBNull(1) ? "SQL Server could not check the query." : reader.GetString(1);
            return number is 207 or 208
                ? new("INVALID", message)
                : new("NOT_CHECKED", "SQL Server could not check database objects: " + message);
        }
        return foundResult ? new("CHECKED") : new("NOT_CHECKED", "SQL Server returned no metadata for this query.");
    }

    private static bool IsSimpleSelect(TSqlScript script)
    {
        if (script.Batches.Count != 1 || script.Batches[0].Statements.Count != 1
            || script.Batches[0].Statements[0] is not SelectStatement { WithCtesAndXmlNamespaces: null, Into: null, QueryExpression: QuerySpecification query }
            || query.FromClause?.TableReferences.Count != 1
            || query.FromClause.TableReferences[0] is not NamedTableReference table
            || table.SchemaObject.Identifiers.Count is < 1 or > 2
            || table.SchemaObject.BaseIdentifier.Value.StartsWith('#')
            || query.WhereClause is not null || query.GroupByClause is not null || query.HavingClause is not null)
            return false;

        return query.SelectElements.All(element => element is SelectStarExpression
            or SelectScalarExpression { Expression: ColumnReferenceExpression });
    }
}
