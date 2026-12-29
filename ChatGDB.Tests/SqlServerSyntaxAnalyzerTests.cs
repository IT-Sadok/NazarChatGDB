using ChatGDB.Services;
using Microsoft.SqlServer.TransactSql.ScriptDom;
using Xunit;

namespace ChatGDB.Tests;

public sealed class SqlServerSyntaxAnalyzerTests
{
    [Fact]
    public void ValidSqlProducesStatementTreeWithoutExecutingIt()
    {
        var result = SqlServerSyntaxAnalyzer.Analyze("SELECT * FROM dbo.Products;");
        Assert.Empty(result.Errors);
        Assert.IsType<SelectStatement>(Assert.Single(Assert.Single(result.Script!.Batches).Statements));
    }

    [Fact]
    public void InvalidSqlReturnsDiagnosticWithLocation()
    {
        var result = SqlServerSyntaxAnalyzer.Analyze("SELEC * FROM dbo.Products;");
        Assert.Null(result.Script);
        var error = Assert.Single(result.Errors);
        Assert.True(error.Line > 0);
        Assert.True(error.Column > 0);
        Assert.False(string.IsNullOrWhiteSpace(error.Message));
    }
}
