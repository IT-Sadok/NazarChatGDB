using ChatGDB.Contracts;

namespace ChatGDB.Endpoints;

internal static class DataSourceErrors
{
    public static IResult NotFound() => Results.Json(
        new ApiError("NOT_FOUND", "Project or data source was not found."),
        statusCode: StatusCodes.Status404NotFound);

    public static IResult Invalid(string message) => Results.BadRequest(new ApiError("VALIDATION_ERROR", message));

    public static IResult ConnectionFailure(ConnectionTestResponse result) => Results.Json(
        new ApiError(result.ErrorCode!, result.Message),
        statusCode: result.ErrorCode == "INVALID_CONNECTION_STRING"
            ? StatusCodes.Status400BadRequest
            : StatusCodes.Status503ServiceUnavailable);
}
