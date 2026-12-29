using ChatGDB.Contracts;

namespace ChatGDB.Services;

public interface ISchemaReader
{
    Task<DatabaseSchema> ReadAsync(string connectionString, CancellationToken cancellationToken);
}
