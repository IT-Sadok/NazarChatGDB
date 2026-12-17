using ChatGDB.Models;

namespace ChatGDB.Contracts;

public sealed record SaveDataSourceRequest(string Name, DatabaseProvider Provider, string ConnectionString);

public sealed record DataSourceResponse(
    Guid Id,
    Guid ProjectId,
    string Name,
    DatabaseProvider Provider,
    DateTimeOffset CreatedAtUtc);

public sealed record ConnectionTestResponse(bool Connected, string Message);
