using System.Text.Json.Serialization;
using System.Runtime.ExceptionServices;
using ChatGDB.Data;
using ChatGDB.Endpoints;
using ChatGDB.Repositories;
using ChatGDB.Security;
using ChatGDB.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddChatGdbDataProtection(builder.Configuration, builder.Environment);
builder.Services.AddExceptionHandler<DatabaseExceptionHandler>();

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
builder.Services.AddScoped<SqlValidationService>();
builder.Services.AddScoped<ISqlObjectChecker, SqlServerObjectChecker>();
builder.Services.AddScoped<ISqlExecutionAccess, DenySqlExecutionAccess>();
builder.Services.AddScoped<ISqlExecutionRunner, SqlExecutionRunner>();
builder.Services.AddScoped<SqlExecutionService>();
builder.Services.AddHttpClient<MetadataSchemaClient>((services, client) =>
{
    var address = services.GetRequiredService<IConfiguration>()["MetadataService:BaseUrl"]
        ?? throw new InvalidOperationException("MetadataService:BaseUrl must be configured for schema refresh.");
    client.BaseAddress = new Uri(address, UriKind.Absolute);
});

var app = builder.Build();
app.UseExceptionHandler(errorApp => errorApp.Run(context =>
{
    var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error
        ?? throw new InvalidOperationException("The exception handler did not receive an exception.");
    ExceptionDispatchInfo.Capture(exception).Throw();
    return Task.CompletedTask;
}));
app.UseStatusCodePages(async statusContext =>
{
    var response = statusContext.HttpContext.Response;
    var error = response.StatusCode switch
    {
        StatusCodes.Status400BadRequest => new ChatGDB.Contracts.ApiError("INVALID_REQUEST", "The HTTP request is invalid."),
        StatusCodes.Status404NotFound => new ChatGDB.Contracts.ApiError("NOT_FOUND", "The requested resource was not found."),
        StatusCodes.Status405MethodNotAllowed => new ChatGDB.Contracts.ApiError("METHOD_NOT_ALLOWED", "The HTTP method is not allowed."),
        _ => null
    };
    if (error is not null) await response.WriteAsJsonAsync(error, statusContext.HttpContext.RequestAborted);
});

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
        : Results.Json(new ChatGDB.Contracts.ApiError("DATABASE_CONNECTION_FAILED", "Could not connect to the configured database."),
            statusCode: StatusCodes.Status503ServiceUnavailable));

app.MapDataSourceEndpoints();

app.Run();
