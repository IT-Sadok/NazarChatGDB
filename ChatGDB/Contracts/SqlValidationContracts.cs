namespace ChatGDB.Contracts;

public sealed record SqlValidationRequest(string? Sql, string? Mode);
public sealed record SqlValidationDiagnostic(int Line, int Column, string Message);
public sealed record SqlValidationResponse(
    bool SyntaxValid,
    string Operation,
    string Decision,
    string Reason,
    bool IsAdvisory,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<SqlValidationDiagnostic> Diagnostics,
    string ObjectCheck = "NOT_CHECKED");

public enum SqlValidationStatus
{
    Success,
    InvalidRequest,
    NotFound
}

public sealed record SqlValidationResult(SqlValidationStatus Status, SqlValidationResponse? Response = null, string? Error = null);
