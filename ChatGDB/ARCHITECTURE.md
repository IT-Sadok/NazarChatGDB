# ChatGDB Architecture

## System Overview

ChatGDB is planned as a microservice-based AI agent for working with databases. Users connect databases to a workspace, create chats, and use natural language to request SQL generation and, when permitted, execution.

## Services and Ownership

| Service | Owns | Main responsibilities |
| --- | --- | --- |
| Workspace Service | Users and workspaces | User accounts, workspace management, ownership checks, and workspace-level resource isolation. |
| Database Service | Database connections and SQL operations | Connection management, schema discovery, SQL validation and execution, and normalized database results. |
| Metadata Service | Searchable database metadata | Metadata storage, table-level chunking, embeddings, semantic search, and context retrieval for the agent. |
| Agent Service | Chats and agent runs | Chat history, run lifecycle, LLM communication, tool calling, permission-aware orchestration, and user-facing results. |

## Main Interactions

1. The Agent Service requests relevant schema context from the Metadata Service for a user's prompt.
2. The Metadata Service searches only metadata available to the current workspace and returns relevant context or a clear insufficient-context result.
3. The Agent Service sends the prompt, chat context, retrieved metadata, and permitted tools to the language model.
4. When a tool call requires schema refresh or SQL validation/execution, the Agent Service calls the Database Service. The Database Service validates workspace access, chat permissions, SQL operation type, and any required user confirmation before execution.
5. The Database Service returns normalized results or structured errors to the Agent Service. The agent may use eligible errors to request a bounded SQL correction, then returns the outcome in the chat.
6. When database schema metadata changes, the Database Service provides the standardized metadata to the Metadata Service for indexing or refresh.
7. Services communicate through REST and RabbitMQ. The specific operation-to-transport mapping, message schemas, retry policy, and ownership of workspace deletion orchestration are decisions to define before implementing those flows.

## Workspace Isolation and Permissions

- Workspace identity must be carried and checked on every operation involving workspace-owned resources.
- Each service must enforce access to resources it owns; an identifier supplied by a caller is not proof of authorization.
- Chat modes are `GENERATE_ONLY`, `READ_ONLY`, and `READ_WRITE`. The Agent Service exposes tools according to the chat mode, and the Database Service independently validates the requested operation before execution.
- Dangerous operations require explicit user confirmation before execution.

## Deferred Scope

Cross-database joins and user-defined logical relationships across databases are low-priority capabilities. Keep them out of the initial implementation unless a task explicitly brings them into scope.

## Decisions to Confirm

- Which REST endpoints and RabbitMQ events connect each service, and which transport is used for each operation.
- How credentials are encrypted, accessed, rotated, and excluded from logs and messages.
- Which SQL dialects, operations, and confirmation rules are supported initially.
- How workspace deletion is coordinated and how partial failures are recovered.
- Which metadata/vector storage technology and embedding model are selected.
- Which service is authoritative for chat permissions and how the Database Service verifies them.
