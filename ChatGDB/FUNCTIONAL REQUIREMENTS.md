# ChatGDB Functional Requirements

This is the canonical, deduplicated requirements list based on the supplied `йоу.txt`. The source repeated the Metadata Service and Agent Service sections with minor wording differences; those sections are consolidated here while retaining their distinct requirements. This document records requested behavior, not technical decisions about how to implement it.

## Database Service

### Data sources

- **DB-DS-01** Add, edit, and delete database connections within a workspace.
- **DB-DS-02** Support multiple database management systems.
- **DB-DS-03** Check connections and store credentials securely.

### Schema and metadata export

- **DB-SCHEMA-01** Read tables, columns, data types, keys, and relationships from a database.
- **DB-SCHEMA-02** Represent discovered schema in a standardized, database-independent format.
- **DB-SCHEMA-03** Send schema metadata to the Metadata Service and support updates.

### SQL validation and execution

- **DB-SQL-01** Validate SQL syntax and compatibility with the selected database dialect.
- **DB-SQL-02** Determine the SQL operation type and whether it is allowed by the caller's permissions.
- **DB-SQL-03** Detect dangerous operations and block forbidden operations.
- **DB-SQL-04** Execute SQL against the selected database.
- **DB-SQL-05** Support permitted read and data-modification operations.
- **DB-SQL-06** Return results in a standardized format.

### Access and errors

- **DB-ACCESS-01** Restrict database access to resources in the current workspace.
- **DB-ACCESS-02** Enforce `GENERATE_ONLY`, `READ_ONLY`, and `READ_WRITE` chat modes.
- **DB-ACCESS-03** Require user confirmation before executing dangerous operations.
- **DB-ERROR-01** Handle connection, validation, and execution errors and return standardized error information to the Agent Service.

### Low-priority cross-database capabilities

- **DB-XDB-01** Query multiple databases in one workspace, including joins across independent databases and database types.
- **DB-XDB-02** Combine, filter, and aggregate results from multiple database sources.
- **DB-XREL-01** Let users create, edit, delete, and validate logical relationships between tables in different databases in one workspace.
- **DB-XREL-02** Store logical relationships without changing physical database schemas and provide them to the Metadata Service.

## Metadata Service

### Metadata lifecycle and embeddings

- **META-DATA-01** Receive registered database metadata from the Database Service.
- **META-DATA-02** Store metadata within its workspace and support updates and deletion.
- **META-EMB-01** Create one metadata chunk per table.
- **META-EMB-02** Generate embeddings for chunks through the OpenAI Embeddings API.
- **META-EMB-03** Store vectors with their original metadata in vector storage.

### Search and context retrieval

- **META-SEARCH-01** Embed search queries and compare them to metadata vectors using cosine similarity.
- **META-SEARCH-02** Select relevant chunks using hard threshold, soft threshold, and top-K.
- **META-SEARCH-03** Use soft-threshold and full-context fallback behavior when similarity is insufficient, subject to the available context budget.
- **META-SEARCH-04** Tell the Agent Service when relevant context cannot be found or the full context exceeds the allowed size.
- **META-CONTEXT-01** Return relevant metadata to the Agent Service.
- **META-CONTEXT-02** Return the schema for a specified table or database, including full database structure when requested.
- **META-CONTEXT-03** Return known table relationships.
- **META-ACCESS-01** Isolate metadata by workspace and search only databases available in the current workspace.
- **META-ERROR-01** Handle embedding, storage, and search errors and return error information to the Agent Service.

### Low-priority cross-database relationships

- **META-XREL-01** Receive user-defined logical cross-database relationships from the Database Service.
- **META-XREL-02** Store and use those relationships when preparing agent context.

## Agent Service

### Chats and agent runs

- **AG-CHAT-01** Create, edit, delete, list, and retrieve chats within a workspace.
- **AG-CHAT-02** Store and retrieve chat message history.
- **AG-CHAT-03** Store a chat's agent access mode.
- **AG-RUN-01** Create an Agent Run for each new user prompt.
- **AG-RUN-02** Manage run lifecycle, including continuation, completion, and cancellation.
- **AG-RUN-03** Coordinate communication with other services during a run.
- **AG-RUN-04** Persist Agent Run state.

### Context and model interaction

- **AG-CONTEXT-01** Retrieve initial context from the Metadata Service using RAG.
- **AG-CONTEXT-02** Build model input from the system prompt, user prompt, schema metadata, conversation history, and available tools.
- **AG-CONTEXT-03** Enforce context-size limits and ask for clarification when context is too large or insufficiently relevant.
- **AG-LLM-01** Communicate with the OpenAI API and use it to generate SQL and make agent decisions.
- **AG-LLM-02** Handle `READY`, `NEEDS_CONTEXT`, `NEEDS_CLARIFICATION`, `UNANSWERABLE`, and `FORBIDDEN` statuses.
- **AG-LLM-03** Generate clarification questions when needed.
- **AG-STATE-01** Use OpenAI Conversation State to support dialogue continuity and resume a run after user clarification.
- **AG-STATE-02** Enforce a per-chat context limit; the source proposes approximately 400,000 tokens depending on the selected model, so this value remains provisional.

### Function calling and SQL requests

- **AG-TOOLS-01** Provide the model with the available function/tool definitions.
- **AG-TOOLS-02** Process tool calls and arguments, invoke the corresponding backend operation, return its result to the model, and support the tool-calling loop.
- **AG-SQL-01** Return generated SQL to the user.
- **AG-SQL-02** Send SQL to the Database Service for validation and, when authorized, execution.
- **AG-SQL-03** Receive execution results from the Database Service and show them in chat.
- **AG-SQL-04** Support multi-database requests; the functional scope does not define whether this means federated execution or another design.

### Permissions and recovery

- **AG-ACCESS-01** Check workspace ownership through the Workspace Service.
- **AG-ACCESS-02** Enforce `GENERATE_ONLY`, `READ_ONLY`, and `READ_WRITE` modes for each chat.
- **AG-ACCESS-03** Expose model tools according to the chat's permissions.
- **AG-ACCESS-04** Obtain user confirmation before dangerous SQL operations.
- **AG-ERROR-01** Handle errors from the OpenAI API and other services.
- **AG-ERROR-02** Return SQL errors to the model for possible correction, with at most two retry attempts.
- **AG-ERROR-03** Allow additional context retrieval or clarification after an error when appropriate.
- **AG-ERROR-04** Tell the user when the agent cannot complete the request.

## Workspace Service

### Users and workspaces

- **WS-USER-01** Register and authenticate users and manage user accounts.
- **WS-SPACE-01** Create, edit, delete, and list workspaces belonging to the current user.
- **WS-SPACE-02** Coordinate removal of associated database connections, metadata, and chats when a workspace is deleted.

### Access and errors

- **WS-ACCESS-01** Check that a workspace belongs to the current user.
- **WS-ACCESS-02** Isolate resources belonging to different workspaces.
- **WS-ACCESS-03** Let other services check workspace existence and ownership.
- **WS-ERROR-01** Handle user/workspace management errors and report insufficient permissions.

## Priority Notes and Open Questions

- Cross-database query execution and cross-database relationships are explicitly low priority.
- The source does not settle supported database engines, vector-storage technology, concrete similarity thresholds, context budgeting rules, SQL safety policy, confirmation UX, inter-service transport per operation, or workspace deletion recovery. These require explicit decisions before implementation; do not infer them from these requirements.
