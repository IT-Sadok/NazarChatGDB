using ChatGDB.Contracts;
using ChatGDB.Endpoints;
using ChatGDB.Models;
using ChatGDB.Services;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace ChatGDB.Tests;

public sealed class SqlValidationHandlerTests
{
    [Fact]
    public async Task ReturnsValidationResultAndStandardErrors()
    {
        var sources = new TestDataSources();
        var projectId = Guid.NewGuid();
        var source = new DataSource(projectId, "test", DatabaseProvider.SqlServer, "unused");
        sources.Items.Add(source);
        var service = new SqlValidationService(sources, new UncheckedSqlObjects());

        var valid = await SqlValidationHandlers.Validate(projectId, source.Id, new("SELECT 1", "READ_ONLY"), service, default);
        var invalid = await SqlValidationHandlers.Validate(projectId, source.Id, new("", "READ_ONLY"), service, default);
        var missing = await SqlValidationHandlers.Validate(Guid.NewGuid(), source.Id, new("SELECT 1", "READ_ONLY"), service, default);

        Assert.Equal(200, Assert.IsAssignableFrom<IStatusCodeHttpResult>(valid).StatusCode);
        Assert.True(Assert.IsType<SqlValidationResponse>(Assert.IsAssignableFrom<IValueHttpResult>(valid).Value).IsAdvisory);
        Assert.Equal(400, Assert.IsAssignableFrom<IStatusCodeHttpResult>(invalid).StatusCode);
        Assert.Equal("VALIDATION_ERROR", Assert.IsType<ApiError>(Assert.IsAssignableFrom<IValueHttpResult>(invalid).Value).Code);
        Assert.Equal(404, Assert.IsAssignableFrom<IStatusCodeHttpResult>(missing).StatusCode);
        Assert.Equal("NOT_FOUND", Assert.IsType<ApiError>(Assert.IsAssignableFrom<IValueHttpResult>(missing).Value).Code);
    }
}
