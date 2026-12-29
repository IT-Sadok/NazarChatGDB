using System.Text.Json;
using ChatGDB.Contracts;
using ChatGDB.Endpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ChatGDB.Tests;

public sealed class DatabaseExceptionHandlerTests
{
    [Fact]
    public async Task InvalidHttpRequestReturnsStandardErrorWithoutExceptionDetails()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var handler = new DatabaseExceptionHandler(NullLogger<DatabaseExceptionHandler>.Instance);

        var handled = await handler.TryHandleAsync(context, new BadHttpRequestException("sensitive detail", 400), default);

        Assert.True(handled);
        Assert.Equal(400, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        var error = await JsonSerializer.DeserializeAsync<ApiError>(context.Response.Body, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(error);
        Assert.Equal("INVALID_REQUEST", error.Code);
        Assert.DoesNotContain("sensitive detail", error.Message);
    }

    [Fact]
    public async Task UnexpectedExceptionIsNotHandled()
    {
        var context = new DefaultHttpContext();
        var handler = new DatabaseExceptionHandler(NullLogger<DatabaseExceptionHandler>.Instance);
        Assert.False(await handler.TryHandleAsync(context, new InvalidOperationException("unexpected"), default));
    }
}
