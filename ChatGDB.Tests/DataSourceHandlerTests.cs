using ChatGDB.Contracts;
using ChatGDB.Endpoints;
using ChatGDB.Models;
using ChatGDB.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace ChatGDB.Tests;

public sealed class DataSourceHandlerTests
{
    [Theory]
    [InlineData("", "Server=localhost")]
    [InlineData("name", "")]
    [InlineData("name", "not a connection string")]
    public async Task CreateRejectsInvalidInput(string name, string connectionString)
    {
        var sources = new TestDataSources();
        var service = new DataSourceService(new TestProjects(), sources, new EphemeralDataProtectionProvider());
        var result = await DataSourceHandlers.Create(Guid.NewGuid(), new SaveDataSourceRequest(name, DatabaseProvider.SqlServer, connectionString), service, default);
        Assert.Equal(400, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        Assert.Equal("VALIDATION_ERROR", Assert.IsType<ApiError>(Assert.IsAssignableFrom<IValueHttpResult>(result).Value).Code);
        Assert.Empty(sources.Items);
    }

    [Fact]
    public async Task CreateReturnsNotFoundForMissingProjectAndCreatedForExistingProject()
    {
        var projects = new TestProjects();
        var sources = new TestDataSources();
        var projectId = Guid.NewGuid();
        var service = new DataSourceService(projects, sources, new EphemeralDataProtectionProvider());
        var request = new SaveDataSourceRequest("test", DatabaseProvider.SqlServer, "Server=localhost");

        var missing = await DataSourceHandlers.Create(projectId, request, service, default);
        projects.Ids.Add(projectId);
        var created = await DataSourceHandlers.Create(projectId, request, service, default);

        Assert.Equal(404, Assert.IsAssignableFrom<IStatusCodeHttpResult>(missing).StatusCode);
        Assert.Equal("NOT_FOUND", Assert.IsType<ApiError>(Assert.IsAssignableFrom<IValueHttpResult>(missing).Value).Code);
        Assert.Equal(201, Assert.IsAssignableFrom<IStatusCodeHttpResult>(created).StatusCode);
        Assert.Single(sources.Items);
    }

    [Fact]
    public async Task UpdateRejectsInvalidInputWithoutChangingSource()
    {
        var sources = new TestDataSources();
        var source = new DataSource(Guid.NewGuid(), "Existing", DatabaseProvider.SqlServer, "protected");
        sources.Items.Add(source);
        var service = new DataSourceService(new TestProjects(), sources, new EphemeralDataProtectionProvider());

        var result = await DataSourceHandlers.Update(source.ProjectId, source.Id,
            new SaveDataSourceRequest("", DatabaseProvider.SqlServer, "Server=localhost"), service, default);

        Assert.Equal(400, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        Assert.Equal("Existing", source.Name);
        Assert.Equal("protected", source.ProtectedConnectionString);
    }

    [Fact]
    public async Task TestConnectionReturnsStandardErrorForInvalidStoredConnection()
    {
        var protection = new EphemeralDataProtectionProvider();
        var sources = new TestDataSources();
        var source = new DataSource(Guid.NewGuid(), "test", DatabaseProvider.SqlServer,
            protection.CreateProtector("ChatGDB.DataSource.ConnectionString.v1").Protect("invalid connection string"));
        sources.Items.Add(source);
        var service = new DataSourceService(new TestProjects(), sources, protection);

        var result = await DataSourceHandlers.TestConnection(source.ProjectId, source.Id, service, default);

        Assert.Equal(400, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        var error = Assert.IsType<ApiError>(Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
        Assert.Equal("INVALID_CONNECTION_STRING", error.Code);
        Assert.DoesNotContain("invalid connection string", error.Message);
    }
}
