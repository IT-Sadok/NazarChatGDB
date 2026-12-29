using ChatGDB.Services;
using Xunit;

namespace ChatGDB.Tests;

public sealed class SqlServerOperationClassifierTests
{
    [Theory]
    [InlineData("SELECT * FROM dbo.Products", "Read")]
    [InlineData("SELECT 'DROP TABLE dbo.Products'", "Read")]
    [InlineData("-- DELETE FROM dbo.Products\nSELECT 1", "Read")]
    [InlineData("WITH c AS (SELECT * FROM dbo.Products) SELECT * FROM c", "Read")]
    [InlineData("INSERT INTO dbo.Products (Name) VALUES ('x')", "Insert")]
    [InlineData("UPDATE dbo.Products SET Name = 'x'", "Update")]
    [InlineData("DELETE FROM dbo.Products", "Delete")]
    [InlineData("DROP TABLE dbo.Products", "Drop")]
    [InlineData("DROP DATABASE ExampleDatabase", "Drop")]
    [InlineData("ALTER TABLE dbo.Products ADD Price int", "Alter")]
    [InlineData("ALTER DATABASE ExampleDatabase SET READ_ONLY", "Alter")]
    [InlineData("EXEC dbo.Recalculate", "Execute")]
    [InlineData("EXEC sp_executesql N'SELECT 1'", "Execute")]
    [InlineData("EXEC ('SELECT 1')", "Execute")]
    [InlineData("CREATE TABLE dbo.NewTable (Id int)", "Unsupported")]
    [InlineData("SELECT 1; DELETE FROM dbo.Products", "Unsupported")]
    [InlineData("SELECT * INTO dbo.Copy FROM dbo.Products", "Unsupported")]
    [InlineData("SELECT NEXT VALUE FOR dbo.OrderSequence", "Unsupported")]
    [InlineData("SELECT dbo.SomeFunction()", "Unsupported")]
    [InlineData("SELECT * FROM dbo.SomeFunction()", "Unsupported")]
    [InlineData("UPDATE dbo.Products SET Name = 'x' OUTPUT inserted.Name INTO dbo.OtherProducts", "Unsupported")]
    [InlineData("SELECT * FROM OPENQUERY(RemoteServer, 'SELECT 1')", "Unsupported")]
    [InlineData("INSERT INTO dbo.Products EXEC dbo.LoadProducts", "Unsupported")]
    [InlineData("SELECT 1\nGO\n", "Unsupported")]
    [InlineData("INSERT INTO dbo.Archive (Id) SELECT deletedRows.Id FROM (DELETE FROM dbo.Products OUTPUT DELETED.Id) AS deletedRows", "Unsupported")]
    public void ClassifiesParsedStatementsConservatively(string sql, string expected)
    {
        var syntax = SqlServerSyntaxAnalyzer.Analyze(sql);
        Assert.Empty(syntax.Errors);
        Assert.Equal(expected, SqlServerOperationClassifier.Classify(syntax.Script!).ToString());
    }

    [Theory]
    [InlineData("SELECT 1\nGO 2\n")]
    [InlineData("SELECT * FROM (DELETE FROM dbo.Products OUTPUT DELETED.*) AS deletedRows")]
    public void ParserRejectsSyntaxItCannotRepresent(string sql)
    {
        var syntax = SqlServerSyntaxAnalyzer.Analyze(sql);
        Assert.Null(syntax.Script);
        Assert.NotEmpty(syntax.Errors);
    }
}
