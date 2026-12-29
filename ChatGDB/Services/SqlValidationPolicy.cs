namespace ChatGDB.Services;

internal static class SqlValidationPolicy
{
    public static (string Decision, string Reason) Evaluate(SqlOperation operation, string mode)
    {
        if (operation == SqlOperation.Unsupported) return ("DENY", "UNSUPPORTED_SQL");
        if (mode == "GENERATE_ONLY") return ("DENY", "GENERATE_ONLY_MODE");
        if (mode == "READ_ONLY")
            return operation == SqlOperation.Read ? ("ALLOW", "READ_OPERATION") : ("DENY", "READ_ONLY_MODE");
        if (mode != "READ_WRITE") return ("DENY", "INVALID_MODE");

        return operation switch
        {
            SqlOperation.Read or SqlOperation.Insert or SqlOperation.Update => ("ALLOW", "READ_WRITE_MODE"),
            SqlOperation.Delete or SqlOperation.Drop or SqlOperation.Alter or SqlOperation.Execute =>
                ("CONFIRMATION_REQUIRED", "DANGEROUS_OPERATION"),
            _ => ("DENY", "UNSUPPORTED_SQL")
        };
    }
}
