using System.Net;
using System.Net.Http.Json;
using ChatGDB.Contracts;
using ChatGDB.Services;
using Xunit;

namespace ChatGDB.Tests;

public sealed class MetadataSchemaClientTests
{
    [Fact]
    public async Task SendsCompleteSchemaToWorkspaceAndDataSource()
    {
        var handler = new CaptureHandler(HttpStatusCode.NoContent);
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://metadata.example/") };
        var workspaceId = Guid.NewGuid();
        var dataSourceId = Guid.NewGuid();
        var schema = new DatabaseSchema([new SchemaTable("dbo", "Products", [], [new SchemaKey("PK_Products", true, ["Id"])])], []);

        await new MetadataSchemaClient(http).ReplaceAsync(workspaceId, dataSourceId, schema, default);

        Assert.Equal(HttpMethod.Put, handler.Method);
        Assert.Equal($"/api/workspaces/{workspaceId}/data-sources/{dataSourceId}/schema", handler.Path);
        Assert.NotNull(handler.Schema);
        Assert.Equal("Products", Assert.Single(handler.Schema.Tables).Name);
        Assert.Equal("Id", Assert.Single(Assert.Single(handler.Schema.Tables).Keys).Columns[0]);
    }

    [Fact]
    public async Task RejectsUnsuccessfulMetadataResponse()
    {
        using var http = new HttpClient(new CaptureHandler(HttpStatusCode.ServiceUnavailable)) { BaseAddress = new Uri("https://metadata.example/") };
        var client = new MetadataSchemaClient(http);
        var exception = await Assert.ThrowsAsync<HttpRequestException>(() => client.ReplaceAsync(Guid.NewGuid(), Guid.NewGuid(), new DatabaseSchema([], []), default));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, exception.StatusCode);
    }

    private sealed class CaptureHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }
        public string? Path { get; private set; }
        public DatabaseSchema? Schema { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Method = request.Method;
            Path = request.RequestUri!.AbsolutePath;
            Schema = await request.Content!.ReadFromJsonAsync<DatabaseSchema>(cancellationToken);
            return new HttpResponseMessage(status);
        }
    }
}
