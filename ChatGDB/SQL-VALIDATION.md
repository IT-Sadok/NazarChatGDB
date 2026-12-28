# SQL Server validation (advisory)

`POST /api/projects/{projectId}/data-sources/{dataSourceId}/sql/validate` reads the existing data source record, parses the supplied SQL as SQL Server 2022 T-SQL, classifies it and applies the supplied mode. The target database is not opened and the SQL is never executed.

Example request:

```json
{
  "sql": "SELECT * FROM dbo.Products",
  "mode": "READ_ONLY"
}
```

The response contains `syntaxValid`, `operation`, `decision`, `reason`, `isAdvisory`, `warnings` and `diagnostics`. `decision` is `ALLOW`, `DENY` or `CONFIRMATION_REQUIRED`. Invalid SQL returns `syntaxValid: false`, `DENY`, and parse diagnostics. Missing or oversized SQL and invalid modes return HTTP 400; an unavailable project/data source returns HTTP 404. The maximum SQL size is 100,000 characters.

Modes and operations:

| Mode | READ | INSERT / UPDATE | DELETE / DROP / ALTER / EXECUTE |
| --- | --- | --- | --- |
| `GENERATE_ONLY` | Deny execution | Deny execution | Deny execution |
| `READ_ONLY` | Allow | Deny | Deny |
| `READ_WRITE` | Allow | Allow | Confirmation required |

The `ALLOW` and `CONFIRMATION_REQUIRED` decisions are advisory only. A client supplies the mode, so neither the mode nor the result proves the caller's permissions. No user confirmation is collected and no execution is performed. A future executor must independently verify a trusted mode, workspace access, the exact confirmed operation, and database permissions. The validator does not resolve tables or columns, verify permissions or the target server version, or evaluate runtime effects.

After successful parsing, `warnings` explains the limits of the analysis for the classified operation.

- `READ` warns that database objects and runtime effects were not checked.
- `INSERT`, `UPDATE` and `DELETE` warn about unchecked triggers and cascading changes. `DROP` and `ALTER` warn about unchecked effects on dependent objects and DDL triggers.
- `EXECUTE` warns that procedure code, dynamic SQL and their effects are not inspected. A standalone `EXEC`, including `EXEC (...)` and `EXEC sp_executesql`, still returns the advisory `CONFIRMATION_REQUIRED` in `READ_WRITE`.
- `UNSUPPORTED` warns that the SQL is outside the supported analysis and its effects were not checked. `syntaxValid: true` means the parser accepted the syntax. Unsupported SQL still returns `DENY` with `reason: UNSUPPORTED_SQL`.

Only one statement is classified. Multiple statements, `GO`, unrecognized statements, `SELECT INTO`, sequences, nested modification, remote rowsets, schema-qualified functions and `OUTPUT INTO` are denied as unsupported. These conservative checks do not prove that the remaining SQL is safe. Unknown constructs must remain denied until deliberately supported and tested.
