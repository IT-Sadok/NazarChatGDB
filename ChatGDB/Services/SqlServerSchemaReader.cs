using ChatGDB.Contracts;
using Microsoft.Data.SqlClient;

namespace ChatGDB.Services;

public sealed class SqlServerSchemaReader : ISchemaReader
{
    public async Task<DatabaseSchema> ReadAsync(string connectionString, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT s.name, t.name, c.name, ty.name, SCHEMA_NAME(ty.schema_id), base.name,
                   c.is_nullable, c.column_id, c.max_length, c.precision, c.scale
            FROM sys.tables AS t
            JOIN sys.schemas AS s ON s.schema_id = t.schema_id
            JOIN sys.columns AS c ON c.object_id = t.object_id
            JOIN sys.types AS ty ON ty.user_type_id = c.user_type_id
            LEFT JOIN sys.types AS base ON base.user_type_id = ty.system_type_id
                AND base.system_type_id = ty.system_type_id
            WHERE t.is_ms_shipped = 0
            ORDER BY s.name, t.name, c.column_id
            """;
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var tables = new Dictionary<(string Schema, string Name), List<SchemaColumn>>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var key = (reader.GetString(0), reader.GetString(1));
            if (!tables.TryGetValue(key, out var columns))
            {
                columns = [];
                tables.Add(key, columns);
            }
            columns.Add(new SchemaColumn(reader.GetString(2), reader.GetString(3), reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetString(5), reader.GetBoolean(6), reader.GetInt32(7),
                reader.GetInt16(8), reader.GetByte(9), reader.GetByte(10)));
        }
        await reader.DisposeAsync();
        var constraints = await new SqlServerSchemaConstraints().ReadAsync(connection, cancellationToken);
        return new DatabaseSchema(
            tables.Select(item => new SchemaTable(item.Key.Schema, item.Key.Name, item.Value,
                constraints.Keys.GetValueOrDefault(item.Key) ?? [])).ToList(),
            constraints.Relationships);
    }
}
