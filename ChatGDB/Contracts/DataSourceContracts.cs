using ChatGDB.Models;
using System.Text.Json.Serialization;

namespace ChatGDB.Contracts;

public sealed record SaveDataSourceRequest(string Name, DatabaseProvider Provider, string ConnectionString);

public sealed record DataSourceResponse(
    Guid Id,
    Guid ProjectId,
    string Name,
    DatabaseProvider Provider,
    DateTimeOffset CreatedAtUtc);

public sealed record ConnectionTestResponse(bool Connected, string Message, [property: JsonIgnore] string? ErrorCode = null);
