using ChatGDB.Contracts;
using ChatGDB.Models;
using ChatGDB.Services;
using Microsoft.Data.SqlClient;

namespace ChatGDB.Endpoints;

public static class DataSourceHandlers
{
    public static async Task<IResult> RefreshSchema(Guid projectId, Guid dataSourceId,
        SchemaDiscoveryService service, MetadataSchemaClient metadataClient, CancellationToken cancellationToken)
    {
        var schema = await service.ReadAsync(projectId, dataSourceId, cancellationToken);
        if (schema is null) return Results.NotFound();
        await metadataClient.ReplaceAsync(projectId, dataSourceId, schema, cancellationToken);
        return Results.NoContent();
    }

    public static async Task<IResult> GetSchema(Guid projectId, Guid dataSourceId,
        SchemaDiscoveryService service, CancellationToken cancellationToken)
    {
        var schema = await service.ReadAsync(projectId, dataSourceId, cancellationToken);
        return schema is null ? Results.NotFound() : Results.Ok(schema);
    }

    public static async Task<IResult> List(
        Guid projectId,
        DataSourceService service,
        CancellationToken cancellationToken)
    {
        var dataSources = await service.ListAsync(projectId, cancellationToken);
        return dataSources is null ? Results.NotFound() : Results.Ok(dataSources);
    }

    public static async Task<IResult> Get(
        Guid projectId,
        Guid dataSourceId,
        DataSourceService service,
        CancellationToken cancellationToken)
    {
        var dataSource = await service.GetAsync(projectId, dataSourceId, cancellationToken);
        return dataSource is null ? Results.NotFound() : Results.Ok(dataSource);
    }

    public static async Task<IResult> Create(
        Guid projectId,
        SaveDataSourceRequest request,
        DataSourceService service,
        CancellationToken cancellationToken)
    {
        var validationProblem = Validate(request);
        if (validationProblem is not null)
        {
            return Results.BadRequest(new { error = validationProblem });
        }

        var dataSource = await service.CreateAsync(projectId, request, cancellationToken);
        return dataSource is null
            ? Results.NotFound()
            : Results.CreatedAtRoute(
                "GetDataSource",
                new { projectId, dataSourceId = dataSource.Id },
                dataSource);
    }

    public static async Task<IResult> Update(
        Guid projectId,
        Guid dataSourceId,
        SaveDataSourceRequest request,
        DataSourceService service,
        CancellationToken cancellationToken)
    {
        var validationProblem = Validate(request);
        if (validationProblem is not null)
        {
            return Results.BadRequest(new { error = validationProblem });
        }

        var dataSource = await service.UpdateAsync(projectId, dataSourceId, request, cancellationToken);
        return dataSource is null ? Results.NotFound() : Results.Ok(dataSource);
    }

    public static async Task<IResult> Delete(
        Guid projectId,
        Guid dataSourceId,
        DataSourceService service,
        CancellationToken cancellationToken)
    {
        var deleted = await service.DeleteAsync(projectId, dataSourceId, cancellationToken);
        return deleted ? Results.NoContent() : Results.NotFound();
    }

    public static async Task<IResult> TestConnection(
        Guid projectId,
        Guid dataSourceId,
        DataSourceService service,
        CancellationToken cancellationToken)
    {
        var result = await service.TestConnectionAsync(projectId, dataSourceId, cancellationToken);
        return result is null ? Results.NotFound() : Results.Ok(result);
    }

    private static string? Validate(SaveDataSourceRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 120)
        {
            return "Name is required and must be at most 120 characters.";
        }

        if (string.IsNullOrWhiteSpace(request.ConnectionString))
        {
            return "ConnectionString is required.";
        }

        if (!Enum.IsDefined(request.Provider) || request.Provider != DatabaseProvider.SqlServer)
        {
            return "Only SqlServer is currently supported.";
        }

        try
        {
            _ = new SqlConnectionStringBuilder(request.ConnectionString);
        }
        catch (ArgumentException)
        {
            return "ConnectionString must be a valid SQL Server connection string.";
        }

        return null;
    }
}
