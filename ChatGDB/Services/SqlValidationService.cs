using ChatGDB.Contracts;
using ChatGDB.Models;
using ChatGDB.Repositories;

namespace ChatGDB.Services;

public sealed class SqlValidationService(IDataSourceRepository repository, ISqlObjectChecker objectChecker)
{
    private const int MaxSqlLength = 100_000;
    private const string AdvisoryWarning = "This is not authorization to execute SQL; the supplied mode is not verified.";

    public async Task<SqlValidationResult> ValidateAsync(
        Guid projectId, Guid dataSourceId, SqlValidationRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Sql) || request.Sql.Length > MaxSqlLength)
            return new(SqlValidationStatus.InvalidRequest, Error: "SQL is required and must be at most 100000 characters.");
        if (request.Mode is not ("GENERATE_ONLY" or "READ_ONLY" or "READ_WRITE"))
            return new(SqlValidationStatus.InvalidRequest, Error: "Mode must be GENERATE_ONLY, READ_ONLY, or READ_WRITE.");

        var source = await repository.FindByIdAsync(projectId, dataSourceId, cancellationToken);
        if (source is null) return new(SqlValidationStatus.NotFound);
        if (source.Provider != DatabaseProvider.SqlServer)
            return new(SqlValidationStatus.InvalidRequest, Error: "Only SQL Server is currently supported.");

        var syntax = SqlServerSyntaxAnalyzer.Analyze(request.Sql);
        if (syntax.Errors.Count != 0)
            return new(SqlValidationStatus.Success, new SqlValidationResponse(false, "UNKNOWN", "DENY", "SYNTAX_ERROR", true, [AdvisoryWarning],
                syntax.Errors.Select(error => new SqlValidationDiagnostic(error.Line, error.Column, error.Message)).ToList()));

        var operation = SqlServerOperationClassifier.Classify(syntax.Script!);
        var (decision, reason) = SqlValidationPolicy.Evaluate(operation, request.Mode);
        var objectCheck = operation == SqlOperation.Read
            ? await objectChecker.CheckAsync(source, syntax.Script!, request.Sql, cancellationToken)
            : new SqlObjectCheckResult("NOT_CHECKED", "Database objects were not checked: only simple SELECT statements are supported.");
        if (objectCheck.Status == "INVALID")
            return new(SqlValidationStatus.Success, new SqlValidationResponse(true, operation.ToString().ToUpperInvariant(),
                "DENY", "OBJECT_NOT_FOUND", true, [AdvisoryWarning],
                [new SqlValidationDiagnostic(0, 0, objectCheck.Message!)], objectCheck.Status));
        string[] warnings = operation switch
        {
            SqlOperation.Execute => [AdvisoryWarning,
                "EXEC can run a stored procedure or dynamic SQL. The code it runs and any side effects are not inspected."],
            SqlOperation.Insert or SqlOperation.Update or SqlOperation.Delete => [AdvisoryWarning,
                "This statement may change other data through triggers or cascading changes. Those effects were not checked."],
            SqlOperation.Drop or SqlOperation.Alter => [AdvisoryWarning,
                "This statement may affect dependent objects or fire DDL triggers. Those effects were not checked."],
            SqlOperation.Unsupported => [AdvisoryWarning,
                "The SQL parsed, but its statements or constructs are outside the supported analysis. The request was denied and its effects were not checked."],
            _ => [AdvisoryWarning, "Runtime effects were not checked."]
        };
        if (objectCheck.Status != "CHECKED")
            warnings = [.. warnings, objectCheck.Message ?? "Database objects were not checked."];
        return new(SqlValidationStatus.Success, new SqlValidationResponse(true, operation.ToString().ToUpperInvariant(),
            decision, reason, true, warnings, [], objectCheck.Status));
    }
}
