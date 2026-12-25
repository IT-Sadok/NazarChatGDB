namespace ChatGDB.Contracts;

public enum SaveDataSourceStatus
{
    Success,
    Invalid,
    NotFound
}

public sealed record SaveDataSourceResult(SaveDataSourceStatus Status, DataSourceResponse? DataSource = null, string? Error = null);
