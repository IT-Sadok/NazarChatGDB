namespace ChatGDB.Contracts;

public sealed record DatabaseSchema(IReadOnlyList<SchemaTable> Tables);
public sealed record SchemaTable(string Schema, string Name, IReadOnlyList<SchemaColumn> Columns);
/// <param name="MaxLengthBytes">SQL Server maximum length in bytes; -1 denotes a MAX or XML type.</param>
public sealed record SchemaColumn(string Name, string DataType, string DataTypeSchema, string? BaseDataType,
    bool IsNullable, int Ordinal, int MaxLengthBytes, byte Precision, byte Scale);
