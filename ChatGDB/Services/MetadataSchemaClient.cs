using System.Net.Http.Json;
using ChatGDB.Contracts;

namespace ChatGDB.Services;

public sealed class MetadataSchemaClient(HttpClient client)
{
    public async Task ReplaceAsync(Guid workspaceId, Guid dataSourceId, DatabaseSchema schema, CancellationToken cancellationToken)
    {
        var path = $"/api/workspaces/{workspaceId}/data-sources/{dataSourceId}/schema";
        using var response = await client.PutAsJsonAsync(path, schema, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
