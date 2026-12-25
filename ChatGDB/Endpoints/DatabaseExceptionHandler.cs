using ChatGDB.Contracts;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;

namespace ChatGDB.Endpoints;

public sealed class DatabaseExceptionHandler(ILogger<DatabaseExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is BadHttpRequestException badRequest)
        {
            context.Response.StatusCode = badRequest.StatusCode;
            await context.Response.WriteAsJsonAsync(
                new ApiError("INVALID_REQUEST", "The HTTP request is invalid."), cancellationToken);
            return true;
        }

        if (exception is not SqlException sqlException) return false;

        logger.LogError("SQL Server error {ErrorNumber}; request {TraceId}", sqlException.Number, context.TraceIdentifier);
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(
            new ApiError("DATABASE_ERROR", "The database operation could not be completed."), cancellationToken);
        return true;
    }
}
