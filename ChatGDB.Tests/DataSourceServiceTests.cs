using ChatGDB.Contracts;
using ChatGDB.Models;
using ChatGDB.Services;
using Microsoft.AspNetCore.DataProtection;
using Xunit;

namespace ChatGDB.Tests;

public sealed class DataSourceServiceTests
{
    private readonly TestProjects projects = new();
    private readonly TestDataSources sources = new();
    private readonly EphemeralDataProtectionProvider protection = new();
    private readonly Guid projectId = Guid.NewGuid();
    private DataSourceService Service => new(projects, sources, protection);
    private static SaveDataSourceRequest Request(string name = " Example ", string connection = "Server=localhost;Password=secret") =>
        new(name, DatabaseProvider.SqlServer, connection);

    [Fact]
    public async Task CreateProtectsCredentialsAndTrimsName()
    {
        projects.Ids.Add(projectId);
        var result = await Service.CreateAsync(projectId, Request(), default);
        Assert.NotNull(result);
        Assert.Equal("Example", result.Name);
        var stored = Assert.Single(sources.Items);
        Assert.DoesNotContain("secret", stored.ProtectedConnectionString);
        Assert.Equal(Request().ConnectionString, protection.CreateProtector("ChatGDB.DataSource.ConnectionString.v1").Unprotect(stored.ProtectedConnectionString));
    }

    [Fact]
    public async Task MissingProjectCannotCreateOrList()
    {
        Assert.Null(await Service.CreateAsync(projectId, Request(), default));
        Assert.Null(await Service.ListAsync(projectId, default));
        Assert.Empty(sources.Items);
    }

    [Fact]
    public async Task UpdateReplacesNameAndProtectedConnection()
    {
        projects.Ids.Add(projectId);
        var created = await Service.CreateAsync(projectId, Request(), default);
        var updated = await Service.UpdateAsync(projectId, created!.Id, Request(" New ", "Server=other"), default);
        Assert.Equal("New", updated!.Name);
        Assert.Equal("Server=other", protection.CreateProtector("ChatGDB.DataSource.ConnectionString.v1").Unprotect(Assert.Single(sources.Items).ProtectedConnectionString));
    }

    [Fact]
    public async Task OperationsAreScopedToProject()
    {
        projects.Ids.Add(projectId);
        var other = Guid.NewGuid();
        projects.Ids.Add(other);
        var created = await Service.CreateAsync(projectId, Request(), default);
        Assert.Empty((await Service.ListAsync(other, default))!);
        Assert.Null(await Service.GetAsync(other, created!.Id, default));
        Assert.Null(await Service.UpdateAsync(other, created.Id, Request(), default));
        Assert.Null(await Service.TestConnectionAsync(other, created.Id, default));
        Assert.False(await Service.DeleteAsync(other, created.Id, default));
        Assert.NotNull(await Service.GetAsync(projectId, created.Id, default));
        Assert.True(await Service.DeleteAsync(projectId, created.Id, default));
        Assert.Null(await Service.GetAsync(projectId, created.Id, default));
    }
}
