namespace ChatGDB.Contracts;

internal sealed record SqlExecutionResult(
    IReadOnlyList<SqlResultSet> ResultSets,
    int? RowsAffected,
    bool IsTruncated);

internal sealed record SqlResultSet(
    IReadOnlyList<SqlResultColumn> Columns,
    IReadOnlyList<IReadOnlyList<object?>> Rows);

internal sealed record SqlResultColumn(string Name, string DataType);
