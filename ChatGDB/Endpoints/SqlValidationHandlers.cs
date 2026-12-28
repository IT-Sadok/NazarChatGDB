using ChatGDB.Contracts;
using ChatGDB.Services;

namespace ChatGDB.Endpoints;

public static class SqlValidationHandlers
{
    public static async Task<IResult> Validate(Guid projectId, Guid dataSourceId, SqlValidationRequest request,
        SqlValidationService service, CancellationToken cancellationToken)
    {
        var result = await service.ValidateAsync(projectId, dataSourceId, request, cancellationToken);
        return result.Status switch
        {
            SqlValidationStatus.InvalidRequest => DataSourceErrors.Invalid(result.Error!),
            SqlValidationStatus.NotFound => DataSourceErrors.NotFound(),
            SqlValidationStatus.Success => Results.Ok(result.Response),
            _ => throw new InvalidOperationException("Unknown SQL validation status.")
        };
    }
}
