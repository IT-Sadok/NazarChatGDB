using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace ChatGDB.Services;

internal sealed record SqlSyntaxError(int Line, int Column, string Message);
internal sealed record SqlSyntaxAnalysis(TSqlScript? Script, IReadOnlyList<SqlSyntaxError> Errors);

internal static class SqlServerSyntaxAnalyzer
{
    public static SqlSyntaxAnalysis Analyze(string sql)
    {
        var parser = new TSql160Parser(initialQuotedIdentifiers: true);
        using var input = new StringReader(sql);
        var fragment = parser.Parse(input, out var errors);
        if (errors.Count != 0)
            return new SqlSyntaxAnalysis(null, errors.Select(error =>
                new SqlSyntaxError(error.Line, error.Column, error.Message)).ToList());

        return new SqlSyntaxAnalysis(
            fragment as TSqlScript ?? throw new InvalidOperationException("The SQL parser did not return a script."), []);
    }
}
