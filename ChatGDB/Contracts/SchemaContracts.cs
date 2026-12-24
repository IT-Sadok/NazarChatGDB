namespace ChatGDB.Contracts;

public sealed record DatabaseSchema(IReadOnlyList<SchemaTable> Tables, IReadOnlyList<SchemaRelationship> Relationships);
public sealed record SchemaTable(string Schema, string Name, IReadOnlyList<SchemaColumn> Columns, IReadOnlyList<SchemaKey> Keys);
public sealed record SchemaKey(string Name, bool IsPrimary, IReadOnlyList<string> Columns);
public sealed record SchemaRelationship(string Name, string Schema, string Table, string ReferencedSchema,
    string ReferencedTable, IReadOnlyList<SchemaColumnPair> Columns);
public sealed record SchemaColumnPair(string Column, string ReferencedColumn);
/// <param name="MaxLengthBytes">SQL Server maximum length in bytes; -1 denotes a MAX or XML type.</param>
public sealed record SchemaColumn(string Name, string DataType, string DataTypeSchema, string? BaseDataType,
    bool IsNullable, int Ordinal, int MaxLengthBytes, byte Precision, byte Scale);
