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
        Assert.Empty(sources.Items);
    }
}
