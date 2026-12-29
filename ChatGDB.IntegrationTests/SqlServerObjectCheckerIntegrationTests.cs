using ChatGDB.Models;
using ChatGDB.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using Xunit;

namespace ChatGDB.IntegrationTests;

public sealed class SqlServerObjectCheckerIntegrationTests
{
    [Theory]
    [InlineData("SELECT Name FROM dbo.Customers", "CHECKED", null)]
    [InlineData("SELECT Name FROM dbo.MissingTable", "INVALID", "MissingTable")]
    [InlineData("SELECT MissingColumn FROM dbo.Customers", "INVALID", "MissingColumn")]
    [InlineData("SELECT Name FROM dbo.Customers WHERE Id = 1", "NOT_CHECKED", "only simple SELECT")]
    public async Task ChecksObjectsWithoutExecutingTheQuery(string sql, string status, string? messagePart)
    {
        var connectionString = Environment.GetEnvironmentVariable("CHATGDB_OBJECT_TEST_CONNECTION")
            ?? throw new InvalidOperationException("Set CHATGDB_OBJECT_TEST_CONNECTION to the isolated ChatGDB_DemoShop database.");
        if (new SqlConnectionStringBuilder(connectionString).InitialCatalog != "ChatGDB_DemoShop")
            throw new InvalidOperationException("Object checks require the isolated ChatGDB_DemoShop database.");
        var protection = new EphemeralDataProtectionProvider();
        var protectedValue = protection.CreateProtector("ChatGDB.DataSource.ConnectionString.v1").Protect(connectionString);
        var source = new DataSource(Guid.NewGuid(), "test", DatabaseProvider.SqlServer, protectedValue);
        var syntax = SqlServerSyntaxAnalyzer.Analyze(sql);

        var result = await new SqlServerObjectChecker(protection).CheckAsync(source, syntax.Script!, sql, default);

        Assert.Equal(status, result.Status);
        if (messagePart is not null) Assert.Contains(messagePart, result.Message);
    }
}
