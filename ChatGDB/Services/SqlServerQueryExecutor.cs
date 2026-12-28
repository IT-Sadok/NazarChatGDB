using System.Data.Common;
using ChatGDB.Contracts;
using Microsoft.Data.SqlClient;

namespace ChatGDB.Services;

internal static class SqlServerQueryExecutor
{
    private const int MaxResultSets = 16;
    private const int MaxRows = 1_000;
    private const int CommandTimeoutSeconds = 30;

    internal static async Task<SqlExecutionResult> ExecuteAsync(
        string connectionString, string sql, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var syntax = SqlServerSyntaxAnalyzer.Analyze(sql);
        if (syntax.Script is null || SqlServerOperationClassifier.Classify(syntax.Script)
            is not (SqlOperation.Read or SqlOperation.Insert or SqlOperation.Update))
            throw new ArgumentException("Execution supports one classified SELECT, INSERT, or UPDATE statement.", nameof(sql));

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = CommandTimeoutSeconds };
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await ReadResultAsync(reader, cancellationToken);
    }

    internal static async Task<SqlExecutionResult> ReadResultAsync(DbDataReader reader, CancellationToken cancellationToken)
    {
        var resultSets = new List<SqlResultSet>();
        var remainingRows = MaxRows;
        var isTruncated = false;

        do
        {
            if (reader.FieldCount == 0) continue;
            if (resultSets.Count == MaxResultSets)
            {
                isTruncated = true;
                continue;
            }

            var columns = new SqlResultColumn[reader.FieldCount];
            for (var ordinal = 0; ordinal < columns.Length; ordinal++)
                columns[ordinal] = new SqlResultColumn(reader.GetName(ordinal), reader.GetDataTypeName(ordinal));

            var rows = new List<IReadOnlyList<object?>>();
            while (await reader.ReadAsync(cancellationToken))
            {
                if (remainingRows == 0)
                {
                    isTruncated = true;
                    break;
                }

                var row = new object?[columns.Length];
                for (var ordinal = 0; ordinal < columns.Length; ordinal++)
                {
                    var value = reader.GetValue(ordinal);
                    row[ordinal] = value is DBNull ? null : value;
                }
                rows.Add(row);
                remainingRows--;
            }
            resultSets.Add(new SqlResultSet(columns, rows));
        } while (await reader.NextResultAsync(cancellationToken));

        await reader.CloseAsync();
        var recordsAffected = reader.RecordsAffected;
        return new SqlExecutionResult(resultSets, recordsAffected < 0 ? null : recordsAffected, isTruncated);
    }
}
