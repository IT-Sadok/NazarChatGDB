using ChatGDB.Contracts;
using ChatGDB.Services;

namespace ChatGDB.Endpoints;

public static class DataSourceHandlers
{
    public static async Task<IResult> RefreshSchema(Guid projectId, Guid dataSourceId,
        SchemaDiscoveryService service, MetadataSchemaClient metadataClient, CancellationToken cancellationToken)
    {
        var schema = await service.ReadAsync(projectId, dataSourceId, cancellationToken);
        if (schema is null) return DataSourceErrors.NotFound();
        await metadataClient.ReplaceAsync(projectId, dataSourceId, schema, cancellationToken);
        return Results.NoContent();
    }

    public static async Task<IResult> GetSchema(Guid projectId, Guid dataSourceId,
        SchemaDiscoveryService service, CancellationToken cancellationToken)
    {
        var schema = await service.ReadAsync(projectId, dataSourceId, cancellationToken);
        return schema is null ? DataSourceErrors.NotFound() : Results.Ok(schema);
    }

    public static async Task<IResult> List(
        Guid projectId,
        DataSourceService service,
        CancellationToken cancellationToken)
    {
        var dataSources = await service.ListAsync(projectId, cancellationToken);
        return dataSources is null ? DataSourceErrors.NotFound() : Results.Ok(dataSources);
    }

    public static async Task<IResult> Get(
        Guid projectId,
        Guid dataSourceId,
        DataSourceService service,
        CancellationToken cancellationToken)
    {
        var dataSource = await service.GetAsync(projectId, dataSourceId, cancellationToken);
        return dataSource is null ? DataSourceErrors.NotFound() : Results.Ok(dataSource);
    }

    public static async Task<IResult> Create(
        Guid projectId,
        SaveDataSourceRequest request,
        DataSourceService service,
        CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(projectId, request, cancellationToken);
        return result.Status switch
        {
            SaveDataSourceStatus.Invalid => DataSourceErrors.Invalid(result.Error!),
            SaveDataSourceStatus.NotFound => DataSourceErrors.NotFound(),
            SaveDataSourceStatus.Success => Results.CreatedAtRoute(
                "GetDataSource",
                new { projectId, dataSourceId = result.DataSource!.Id },
                result.DataSource),
            _ => throw new InvalidOperationException("Unknown data source save status.")
        };
    }

    public static async Task<IResult> Update(
        Guid projectId,
        Guid dataSourceId,
        SaveDataSourceRequest request,
        DataSourceService service,
        CancellationToken cancellationToken)
    {
        var result = await service.UpdateAsync(projectId, dataSourceId, request, cancellationToken);
        return result.Status switch
        {
            SaveDataSourceStatus.Invalid => DataSourceErrors.Invalid(result.Error!),
            SaveDataSourceStatus.NotFound => DataSourceErrors.NotFound(),
            SaveDataSourceStatus.Success => Results.Ok(result.DataSource),
            _ => throw new InvalidOperationException("Unknown data source save status.")
        };
    }

    public static async Task<IResult> Delete(
        Guid projectId,
        Guid dataSourceId,
        DataSourceService service,
        CancellationToken cancellationToken)
    {
        var deleted = await service.DeleteAsync(projectId, dataSourceId, cancellationToken);
        return deleted ? Results.NoContent() : DataSourceErrors.NotFound();
    }

    public static async Task<IResult> TestConnection(
        Guid projectId,
        Guid dataSourceId,
        DataSourceService service,
        CancellationToken cancellationToken)
    {
        var result = await service.TestConnectionAsync(projectId, dataSourceId, cancellationToken);
        if (result is null) return DataSourceErrors.NotFound();
        return result.Connected ? Results.Ok(result) : DataSourceErrors.ConnectionFailure(result);
    }

}
