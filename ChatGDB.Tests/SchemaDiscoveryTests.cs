using ChatGDB.Contracts;
using ChatGDB.Endpoints;
using ChatGDB.Models;
using ChatGDB.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace ChatGDB.Tests;

public sealed class SchemaDiscoveryTests
{
    [Fact]
    public async Task ExistingSourcePassesUnprotectedConnectionAndReturnsSchema()
    {
        var protection = new EphemeralDataProtectionProvider();
        var sources = new TestDataSources();
        var project = Guid.NewGuid();
        var connection = "Server=example;Database=test";
        var source = new DataSource(project, "test", DatabaseProvider.SqlServer,
            protection.CreateProtector("ChatGDB.DataSource.ConnectionString.v1").Protect(connection));
        sources.Items.Add(source);
        var reader = new TestSchemaReader();
        var service = new SchemaDiscoveryService(sources, protection, reader);
        using var cancellation = new CancellationTokenSource();

        var result = await service.ReadAsync(project, source.Id, cancellation.Token);

        Assert.Same(reader.Schema, result);
        Assert.Equal(connection, reader.Connection);
        Assert.Equal(cancellation.Token, reader.Token);
    }

    [Fact]
    public async Task MissingOrOtherProjectSourceReturnsNotFoundWithoutReading()
    {
        var protection = new EphemeralDataProtectionProvider();
        var sources = new TestDataSources();
        var source = new DataSource(Guid.NewGuid(), "test", DatabaseProvider.SqlServer, "unused");
        sources.Items.Add(source);
        var reader = new TestSchemaReader();
        var service = new SchemaDiscoveryService(sources, protection, reader);

        var result = await DataSourceHandlers.GetSchema(Guid.NewGuid(), source.Id, service, default);

        Assert.Equal(404, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        Assert.Null(await service.ReadAsync(source.ProjectId, Guid.NewGuid(), default));
        Assert.Null(reader.Connection);
    }

    private sealed class TestSchemaReader : ISchemaReader
    {
        public DatabaseSchema Schema { get; } = new([new SchemaTable("dbo", "Items", [new SchemaColumn("Id", "int", "sys", null, false, 1, 4, 10, 0)], [])], []);
        public string? Connection { get; private set; }
        public CancellationToken Token { get; private set; }
        public Task<DatabaseSchema> ReadAsync(string connectionString, CancellationToken cancellationToken)
        {
            Connection = connectionString;
            Token = cancellationToken;
            return Task.FromResult(Schema);
        }
    }
}
