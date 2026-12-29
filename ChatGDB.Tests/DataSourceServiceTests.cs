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
        Assert.Equal(SaveDataSourceStatus.Success, result.Status);
        Assert.NotNull(result.DataSource);
        Assert.Equal("Example", result.DataSource.Name);
        var stored = Assert.Single(sources.Items);
        Assert.DoesNotContain("secret", stored.ProtectedConnectionString);
        Assert.Equal(Request().ConnectionString, protection.CreateProtector("ChatGDB.DataSource.ConnectionString.v1").Unprotect(stored.ProtectedConnectionString));
    }

    [Fact]
    public async Task MissingProjectCannotCreateOrList()
    {
        Assert.Equal(SaveDataSourceStatus.NotFound, (await Service.CreateAsync(projectId, Request(), default)).Status);
        Assert.Null(await Service.ListAsync(projectId, default));
        Assert.Empty(sources.Items);
    }

    [Fact]
    public async Task UpdateReplacesNameAndProtectedConnection()
    {
        projects.Ids.Add(projectId);
        var created = (await Service.CreateAsync(projectId, Request(), default)).DataSource!;
        var updated = await Service.UpdateAsync(projectId, created.Id, Request(" New ", "Server=other"), default);
        Assert.Equal(SaveDataSourceStatus.Success, updated.Status);
        Assert.Equal("New", updated.DataSource!.Name);
        Assert.Equal("Server=other", protection.CreateProtector("ChatGDB.DataSource.ConnectionString.v1").Unprotect(Assert.Single(sources.Items).ProtectedConnectionString));
    }

    [Fact]
    public async Task OperationsAreScopedToProject()
    {
        projects.Ids.Add(projectId);
        var other = Guid.NewGuid();
        projects.Ids.Add(other);
        var created = (await Service.CreateAsync(projectId, Request(), default)).DataSource!;
        Assert.Empty((await Service.ListAsync(other, default))!);
        Assert.Null(await Service.GetAsync(other, created!.Id, default));
        Assert.Equal(SaveDataSourceStatus.NotFound, (await Service.UpdateAsync(other, created.Id, Request(), default)).Status);
        Assert.Null(await Service.TestConnectionAsync(other, created.Id, default));
        Assert.False(await Service.DeleteAsync(other, created.Id, default));
        Assert.NotNull(await Service.GetAsync(projectId, created.Id, default));
        Assert.True(await Service.DeleteAsync(projectId, created.Id, default));
        Assert.Null(await Service.GetAsync(projectId, created.Id, default));
    }

    [Theory]
    [InlineData("", "Server=localhost", 0, "Name is required and must be at most 120 characters.")]
    [InlineData("name", "", 0, "ConnectionString is required.")]
    [InlineData("name", "invalid connection string", 0, "ConnectionString must be a valid SQL Server connection string.")]
    [InlineData("name", "Server=localhost", 999, "Only SqlServer is currently supported.")]
    public async Task InvalidInputIsRejectedForCreateAndUpdate(string name, string connection, int provider, string expectedError)
    {
        projects.Ids.Add(projectId);
        var source = new DataSource(projectId, "Existing", DatabaseProvider.SqlServer, "protected");
        sources.Items.Add(source);
        var request = new SaveDataSourceRequest(name, (DatabaseProvider)provider, connection);

        var created = await Service.CreateAsync(projectId, request, default);
        var updated = await Service.UpdateAsync(projectId, source.Id, request, default);

        Assert.Equal(SaveDataSourceStatus.Invalid, created.Status);
        Assert.Equal(expectedError, created.Error);
        Assert.Equal(SaveDataSourceStatus.Invalid, updated.Status);
        Assert.Equal(expectedError, updated.Error);
        Assert.Same(source, Assert.Single(sources.Items));
        Assert.Equal("Existing", source.Name);
        Assert.Equal("protected", source.ProtectedConnectionString);
    }
}
