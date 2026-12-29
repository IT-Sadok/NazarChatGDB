# ChatGDB Developing Plan

## Current focus

For now, development is focused on the **Database Service**. We will decide what to build next after we have implemented and reviewed the Database Service work. This plan does not set the implementation order for Metadata Service, Agent Service, or Workspace Service.

`FUNCTIONAL REQUIREMENTS.md` contains the current functional requirements and may change. Treat this plan as a working outline, not a fixed commitment. Use the requirements and architecture documents as helpful context for the task at hand; do not require complete alignment across documents before proceeding.

## Database Service work outline

Break work into small vertical tasks as each feature is taken up. Requirement IDs below are pointers to the current requirements; they may need updating if those requirements change.

### 1. Data source management

- SQL Server is the only selected engine for the current phase. Workspace authorization is deferred; project-scoped lookup alone is not authorization. Data Protection uses a stable application identity and protected persistent key storage; deployment must provide and back up the shared key ring and certificate. Existing connections protected under the former application identity require re-entry or a separate migration. See `DATA-PROTECTION.md`.
- Defer workspace-specific protection of connection strings. Decide how workspaces relate to projects, and how to provision, store, rotate, back up, and revoke separate workspace keys and certificates. Plan migration of existing protected connection strings and test isolation and recovery. The current shared key ring and certificate do not provide isolation against their compromise.
- Manage database connections within a workspace: add, edit, delete, and test connections. Requirements: DB-DS-01, DB-DS-03.
- SQL Server is the only supported engine in the current phase; further engines are deferred. Requirement: DB-DS-02 remains incomplete.
- Enforce workspace boundaries for connection operations and return useful connection errors. Requirements: DB-ACCESS-01, DB-ERROR-01.

### 2. Schema discovery and metadata handoff

- SQL Server discovery exposes tables, columns, primary and unique constraints, and foreign-key relationships through `GET /api/projects/{projectId}/data-sources/{dataSourceId}/schema`. Column lengths are SQL Server byte lengths (`-1` denotes a max-length type); type schema and underlying system type are included where available.
- `POST /api/projects/{projectId}/data-sources/{dataSourceId}/schema/refresh` reads the current schema and sends it to the configured Metadata Service. Set `MetadataService:BaseUrl` to the Metadata Service origin. The agreed contract is `PUT /api/workspaces/{workspaceId}/data-sources/{dataSourceId}/schema` with the complete schema JSON; repeated PUT replaces the prior schema. The current project ID is used as the workspace ID. A non-success response propagates as a failure. The receiving service is not implemented here.
- Endpoints currently scope lookup by project ID but do not authenticate or authorize the caller. Do not expose them to untrusted users until workspace authorization is implemented. Expected Database Service errors use the format documented in `ERRORS.md`; unexpected errors still propagate. Automated SQL Server schema integration tests run separately against an isolated database; see `../ChatGDB.IntegrationTests/README.md`.
- Read tables, columns, types, keys, and relationships from a connected database. Requirement: DB-SCHEMA-01.
- Convert provider-specific schema to a standardized representation. Requirement: DB-SCHEMA-02.
- Send schema metadata to Metadata Service and support refresh/update using the agreed REST contract. End-to-end verification awaits the Metadata Service. Requirement: DB-SCHEMA-03.

### 3. SQL validation and permissions

- Future work: check the connected database user's permissions and compatibility with the actual SQL Server version. These checks are separate from workspace authorization and trusted chat-mode enforcement.
- `POST /api/projects/{projectId}/data-sources/{dataSourceId}/sql/validate` parses one SQL Server 2022 T-SQL statement without executing it. For supported simple SELECTs it also opens the target database to check objects via SQL Server metadata. It reports syntax diagnostics, operation and an advisory decision for the supplied chat mode. The project-scoped lookup does not authorize the caller; the supplied mode and the result are not trusted execution permissions.
- `GENERATE_ONLY` does not permit execution; `READ_ONLY` permits classified reads; `READ_WRITE` permits classified reads, inserts and updates, and requires confirmation for deletes, DROP, ALTER and EXEC. Unknown or unsupported constructs, multi-statement scripts and `GO` are denied. Confirmation is only a decision in this phase: no user confirmation or execution occurs here.
- Object checks cover only the simple SELECT forms documented in `SQL-VALIDATION.md`; other forms are explicitly marked unchecked. Target-server version, caller privileges, procedures, triggers, dynamic SQL and runtime side effects are not independently verified. An EXEC result includes an explicit warning. These advisory results must not be used as an authorization or execution boundary; authoritative modes and confirmation must be checked independently when execution is implemented.
- Validate SQL syntax and compatibility with the selected database dialect. Requirement: DB-SQL-01.
- Classify SQL operations and enforce the applicable chat permissions. Requirements: DB-SQL-02, DB-ACCESS-02.
- Block forbidden or dangerous operations and require user confirmation where applicable. Requirements: DB-SQL-03, DB-ACCESS-03.

### 4. SQL execution and results

- The internal SQL Server executor accepts a single statement classified by the SQL analyzer, including `SELECT`, `INSERT`, `UPDATE`, `DELETE`, `DROP`, `ALTER` and `EXEC`; unclassified statements are rejected. It takes no chat mode or advisory validation result and has no HTTP route. Before exposing execution, Database Service must verify workspace access, the authoritative chat mode and any required confirmation for the specific SQL and data source.
- An internal execution service now requires an authenticated principal and asks `ISqlExecutionAccess` about the user, project, data source, chat, exact SQL and operation before loading the connection or calling the executor. The registered implementation always denies. A future implementation must verify these values against trusted identity, workspace membership, chat permissions and any required confirmation. The caller must supply a principal established by authentication middleware, not client-provided claims. No external authorization contract or execution endpoint is implemented yet; the existing low-level executor must not be exposed directly.
- Execution returns ordered columns with provider type names, positional rows with `null` for SQL `NULL`, and the driver's affected-row count when available. It retains up to 16 result sets and 1,000 rows total and reports any truncation. These limits count results and rows; individual values can still be large. The driver receives a 30-second command timeout and the caller's cancellation token. The executor does not retry commands. A failed or cancelled write can have an unknown outcome and must not be replayed automatically.
- The result model is internal. Provider errors propagate to the caller. The existing HTTP database error handler can normalize SQL Server exceptions when an authorized endpoint is added. The Agent Service request and response contract remains to be agreed.
- Read-only SQL Server integration tests cover the internal executor's result columns and row truncation. An authenticated execution endpoint and end-to-end authorization still depend on the Workspace and Agent Service contracts.
- Execute permitted SQL against the selected database, including allowed reads and data changes. Requirements: DB-SQL-04, DB-SQL-05.
- Return results in a standardized format. Requirement: DB-SQL-06.
- Return standardized connection, validation, and execution errors to Agent Service. Requirement: DB-ERROR-01.

### 5. Low-priority work to revisit later

Cross-database query execution and user-defined cross-database relationships are marked low priority in the current requirements. Revisit them after the Database Service's initial scope is implemented and reviewed, and only bring them into the active plan when requested. Requirements: DB-XDB-01, DB-XDB-02, DB-XREL-01, DB-XREL-02.

## Breaking down the next Database Service task

For the specific task being considered, identify the relevant requirement IDs when available, user scenario, acceptance criteria, owning component, dependencies, and test ideas. Consult `FUNCTIONAL REQUIREMENTS.md`, this plan, or `ARCHITECTURE.md` when useful. If a document appears stale or conflicts with the user's current direction, call out the relevant discrepancy and proceed from the current task instructions rather than trying to reconcile every document.
