using System.Net;
using ChatGDB.Contracts;
using ChatGDB.Endpoints;
using ChatGDB.Models;
using ChatGDB.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace ChatGDB.Tests;

public sealed class SchemaRefreshTests
{
    [Theory]
    [InlineData(true, 204, 1)]
    [InlineData(false, 404, 0)]
    public async Task RefreshOnlySendsSchemaForSourceInProject(bool sourceInProject, int expectedStatus, int expectedRequests)
    {
        var protection = new EphemeralDataProtectionProvider();
        var sources = new TestDataSources();
        var projectId = Guid.NewGuid();
        var source = new DataSource(projectId, "test", DatabaseProvider.SqlServer,
            protection.CreateProtector("ChatGDB.DataSource.ConnectionString.v1").Protect("Server=example"));
        sources.Items.Add(source);
        var schemaService = new SchemaDiscoveryService(sources, protection, new StubReader());
        var handler = new CountingHandler();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://metadata.example/") };

        var result = await DataSourceHandlers.RefreshSchema(sourceInProject ? projectId : Guid.NewGuid(), source.Id,
            schemaService, new MetadataSchemaClient(http), default);

        Assert.Equal(expectedStatus, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        Assert.Equal(expectedRequests, handler.Requests);
    }

    private sealed class StubReader : ISchemaReader
    {
        public Task<DatabaseSchema> ReadAsync(string connectionString, CancellationToken cancellationToken) =>
            Task.FromResult(new DatabaseSchema([], []));
    }

    private sealed class CountingHandler : HttpMessageHandler
    {
        public int Requests { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        }
    }
}
