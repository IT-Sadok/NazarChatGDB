using System.Text.Json.Serialization;
using ChatGDB.Data;
using ChatGDB.Endpoints;
using ChatGDB.Repositories;
using ChatGDB.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddDataProtection();

var connectionString = builder.Configuration.GetConnectionString("AppDb")
    ?? throw new InvalidOperationException(
        "Database connection string is missing. Set ConnectionStrings:AppDb using .NET User Secrets or the ConnectionStrings__AppDb environment variable.");

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<IApplicationDatabaseRepository, ApplicationDatabaseRepository>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<IDataSourceRepository, DataSourceRepository>();
builder.Services.AddScoped<DataSourceService>();
builder.Services.AddScoped<ISchemaReader, SqlServerSchemaReader>();
builder.Services.AddScoped<SchemaDiscoveryService>();
builder.Services.AddHttpClient<MetadataSchemaClient>((services, client) =>
{
    var address = services.GetRequiredService<IConfiguration>()["MetadataService:BaseUrl"]
        ?? throw new InvalidOperationException("MetadataService:BaseUrl must be configured for schema refresh.");
    client.BaseAddress = new Uri(address, UriKind.Absolute);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "ChatGDB API v1"));
}

app.UseHttpsRedirection();

app.MapGet("/health/database", async (
    IApplicationDatabaseRepository databaseRepository,
    CancellationToken cancellationToken) =>
    await databaseRepository.CanConnectAsync(cancellationToken)
        ? Results.Ok(new { status = "connected" })
        : Results.Problem("Could not connect to the configured database.", statusCode: StatusCodes.Status503ServiceUnavailable));

app.MapDataSourceEndpoints();

app.Run();
