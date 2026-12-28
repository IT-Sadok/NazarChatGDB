using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace ChatGDB.Services;

internal enum SqlOperation
{
    Read,
    Insert,
    Update,
    Delete,
    Drop,
    Alter,
    Execute,
    Unsupported
}

internal static class SqlServerOperationClassifier
{
    public static SqlOperation Classify(TSqlScript script)
    {
        if (script.ScriptTokenStream.Any(token => token.TokenType == TSqlTokenType.Go)
            || script.Batches.Count != 1 || script.Batches[0].Statements.Count != 1)
            return SqlOperation.Unsupported;

        var statement = script.Batches[0].Statements[0];
        if (statement is SelectStatement { Into: not null }) return SqlOperation.Unsupported;
        var visitor = new UnsupportedSqlVisitor();
        statement.Accept(visitor);
        if (visitor.HasUnsupportedConstruct) return SqlOperation.Unsupported;

        return statement switch
        {
            SelectStatement => SqlOperation.Read,
            InsertStatement => SqlOperation.Insert,
            UpdateStatement => SqlOperation.Update,
            DeleteStatement => SqlOperation.Delete,
            ExecuteStatement => SqlOperation.Execute,
            _ when statement.GetType().Name.StartsWith("Drop", StringComparison.Ordinal) => SqlOperation.Drop,
            _ when statement.GetType().Name.StartsWith("Alter", StringComparison.Ordinal) => SqlOperation.Alter,
            _ => SqlOperation.Unsupported
        };
    }

    private sealed class UnsupportedSqlVisitor : TSqlFragmentVisitor
    {
        public bool HasUnsupportedConstruct { get; private set; }
        public override void Visit(NextValueForExpression node) => HasUnsupportedConstruct = true;
        public override void Visit(DataModificationTableReference node) => HasUnsupportedConstruct = true;
        public override void Visit(ExecuteInsertSource node) => HasUnsupportedConstruct = true;
        public override void Visit(OpenQueryTableReference node) => HasUnsupportedConstruct = true;
        public override void Visit(OpenRowsetTableReference node) => HasUnsupportedConstruct = true;
        public override void Visit(BulkOpenRowset node) => HasUnsupportedConstruct = true;
        public override void Visit(AdHocTableReference node) => HasUnsupportedConstruct = true;
        public override void Visit(OpenXmlTableReference node) => HasUnsupportedConstruct = true;
        public override void Visit(SchemaObjectFunctionTableReference node) => HasUnsupportedConstruct = true;
        public override void Visit(OutputIntoClause node) => HasUnsupportedConstruct = true;
        public override void Visit(FunctionCall node)
        {
            if (node.CallTarget is not null) HasUnsupportedConstruct = true;
        }
    }
}
