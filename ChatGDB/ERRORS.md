# Database Service API errors

Expected errors return JSON with a stable `code` and a human-readable `message`. Clients should branch on `code`, not on the message.

| HTTP status | Code | Meaning |
| --- | --- | --- |
| 400 | `INVALID_REQUEST` | The HTTP request could not be parsed or bound. |
| 400 | `VALIDATION_ERROR` | Data source name, provider, or connection string is invalid. |
| 400 | `INVALID_CONNECTION_STRING` | A saved connection string is invalid when testing it. |
| 404 | `NOT_FOUND` | The requested project or data source does not exist. |
| 405 | `METHOD_NOT_ALLOWED` | The HTTP method is not supported for the route. |
| 503 | `DATABASE_CONNECTION_FAILED` | The tested database or application database could not be reached. |
| 500 | `DATABASE_ERROR` | SQL Server reported an error while processing a database operation. |

The test-connection endpoint returns HTTP 200 with `connected: true` when it succeeds. A failed connection test now returns an error response instead of HTTP 200 with `connected: false`.

SQL Server exception messages and connection strings are not returned to clients. Unexpected errors are not classified as database failures; they continue through the application's default exception handling. Metadata Service error normalization and workspace authorization remain deferred.
