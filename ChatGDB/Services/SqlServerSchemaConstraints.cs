using System.Data.Common;
using ChatGDB.Contracts;
using Microsoft.Data.SqlClient;

namespace ChatGDB.Services;

internal sealed class SqlServerSchemaConstraints
{
    internal sealed record SchemaConstraints(Dictionary<(string Schema, string Table), List<SchemaKey>> Keys,
        IReadOnlyList<SchemaRelationship> Relationships);

    public async Task<SchemaConstraints> ReadAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT s.name, t.name, k.name, k.type, c.name
            FROM sys.key_constraints AS k
            JOIN sys.tables AS t ON t.object_id = k.parent_object_id
            JOIN sys.schemas AS s ON s.schema_id = t.schema_id
            JOIN sys.index_columns AS ic ON ic.object_id = t.object_id AND ic.index_id = k.unique_index_id
            JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE t.is_ms_shipped = 0 AND ic.key_ordinal > 0
            ORDER BY s.name, t.name, k.name, ic.key_ordinal;

            SELECT fk.name, ps.name, pt.name, rs.name, rt.name, pc.name, rc.name
            FROM sys.foreign_keys AS fk
            JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
            JOIN sys.tables AS pt ON pt.object_id = fkc.parent_object_id
            JOIN sys.schemas AS ps ON ps.schema_id = pt.schema_id
            JOIN sys.columns AS pc ON pc.object_id = pt.object_id AND pc.column_id = fkc.parent_column_id
            JOIN sys.tables AS rt ON rt.object_id = fkc.referenced_object_id
            JOIN sys.schemas AS rs ON rs.schema_id = rt.schema_id
            JOIN sys.columns AS rc ON rc.object_id = rt.object_id AND rc.column_id = fkc.referenced_column_id
            WHERE pt.is_ms_shipped = 0 AND rt.is_ms_shipped = 0
            ORDER BY ps.name, pt.name, fk.name, fkc.constraint_column_id;
            """;
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await ReadResultsAsync(reader, cancellationToken);
    }

    internal async Task<SchemaConstraints> ReadResultsAsync(DbDataReader reader, CancellationToken cancellationToken)
    {
        var keys = new Dictionary<(string Schema, string Table), List<SchemaKey>>();
        var keyColumns = new Dictionary<(string Schema, string Table, string Name, bool IsPrimary), List<string>>();
        var relations = new Dictionary<(string Name, string Schema, string Table, string ReferencedSchema, string ReferencedTable), List<SchemaColumnPair>>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var key = (reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3) == "PK");
            if (!keyColumns.TryGetValue(key, out var columns)) keyColumns.Add(key, columns = []);
            columns.Add(reader.GetString(4));
        }
        foreach (var (key, columns) in keyColumns)
        {
            var table = (key.Schema, key.Table);
            if (!keys.TryGetValue(table, out var tableKeys)) keys.Add(table, tableKeys = []);
            tableKeys.Add(new SchemaKey(key.Name, key.IsPrimary, columns));
        }
        await reader.NextResultAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var key = (reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4));
            if (!relations.TryGetValue(key, out var columns)) relations.Add(key, columns = []);
            columns.Add(new SchemaColumnPair(reader.GetString(5), reader.GetString(6)));
        }
        return new SchemaConstraints(keys, relations.Select(item => new SchemaRelationship(item.Key.Name, item.Key.Schema,
            item.Key.Table, item.Key.ReferencedSchema, item.Key.ReferencedTable, item.Value)).ToList());
    }
}
