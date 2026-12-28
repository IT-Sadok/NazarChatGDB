namespace ChatGDB.Endpoints;

public static class DataSourceEndpoints
{
    public static IEndpointRouteBuilder MapDataSourceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/projects/{projectId:guid}/data-sources")
            .WithTags("Data Sources");

        group.MapGet("", DataSourceHandlers.List);
        group.MapGet("{dataSourceId:guid}", DataSourceHandlers.Get).WithName("GetDataSource");
        group.MapPost("", DataSourceHandlers.Create);
        group.MapPut("{dataSourceId:guid}", DataSourceHandlers.Update);
        group.MapDelete("{dataSourceId:guid}", DataSourceHandlers.Delete);
        group.MapPost("{dataSourceId:guid}/test-connection", DataSourceHandlers.TestConnection);
        group.MapGet("{dataSourceId:guid}/schema", DataSourceHandlers.GetSchema);
        group.MapPost("{dataSourceId:guid}/schema/refresh", DataSourceHandlers.RefreshSchema);
        group.MapPost("{dataSourceId:guid}/sql/validate", SqlValidationHandlers.Validate);

        return endpoints;
    }
}
