# ChatGDB Project Instructions

These instructions apply only to this repository.

## Error Handling

Never add `try/catch` unless the `catch` block contains explicit recovery logic. Empty `catch` blocks and generic fallbacks (`return null`, `return []`, log-and-continue) are forbidden. If you do not know how to handle an error, let it propagate. A stack trace is more valuable than “soft degradation.”

## Test Failures

When a test fails, identify the root cause before changing anything. Assume production code is wrong until proven otherwise. Never weaken an assertion, broaden a matcher, or add a skip/xfail just to make a test pass. If a test is genuinely wrong, explain exactly what it tested incorrectly and why the new assertion is more accurate.

## File Size Limit

No code file may exceed 300 lines. Before a file reaches this limit, stop and refactor it into modules. Do not write a file intending to split it later—split it first, then continue. This does not apply to documentation, configuration, or generated files.

## Scope Control

Change only the files directly required for the current task. If a change would affect files outside the stated scope—including refactoring, cleanup, or “improvements”—list those files and explain why, then wait for approval. Never rename, move, or delete files without explicit instruction.

## APIs and Remote Services

All external API and remote-service calls must be read-only unless the user explicitly requests a write operation. For any write operation, perform a dry run first and present the expected result. Never perform destructive operations (`DELETE`, `DROP`, overwrite, force-push) without showing the exact command and obtaining confirmation.

## Planning

Before writing code, choose a planning level based on the scope:

- **Changes to 1–2 files:** No written plan is needed. State your approach in one sentence and proceed.
- **Changes to 3 or more files:** Write a brief plan listing every file and the intended change. Get approval before starting.
- **Architectural or cross-cutting changes:** Write a full plan with sequential steps, risks, and a rollback approach. Get approval. Implement in stages, verifying after each stage.

When in doubt, re-plan. A paragraph spent planning costs less than a refactor spent redoing work.

## Accuracy and Sources

When a request depends on freshness (“latest,” “current,” “as of now”):

- Determine the current date and time using PowerShell `Get-Date -Format o` and state it explicitly.
- Prefer official and primary sources (vendor documentation, release notes, changelogs).
- Before using any API or library function, verify that it exists in the documentation for the current version.
- If you cannot verify it, mark it as `UNCONFIRMED`.

## Context7 MCP

Use Context7 when you need library or API documentation. Specify the library using slash syntax when known (for example, `use library /supabase/supabase`). Specify the target version. Request only the minimum documentation needed; do not output large sections.

## Web Search

Use web search only when it materially improves accuracy (current APIs, recent announcements, release notes). Prefer official documentation and primary sources. Record source dates when relevant.

## File Editing

Make the smallest safe change that solves the problem. Preserve existing style and conventions. Prefer small, reviewable patch-style edits over rewriting entire files. After making changes, run the project's standard checks where possible: formatting, linting, tests, build, and type checking.

## Reading Project Documents (PDFs, Downloads, Long Texts, CSV)

Read the entire document first. Draft the output. Before finalizing, reread the source to verify factual accuracy, ensure no details were invented, and preserve the original wording and style unless the user explicitly requested a rewrite. If you paraphrase, label it clearly as a paraphrase.

## Secrets and Sensitive Data

Never print secrets (tokens, private keys, credentials) to the terminal. Do not ask users to paste secrets. Avoid commands that may expose secrets (for example, broad environment-variable dumps or `cat ~/.ssh/*`). Prefer existing authenticated CLIs. Redact sensitive strings from any output you display.

## Definition of Done

A task is complete when:

- The requested change has been implemented, or the question has been answered.
- A build has been attempted when source code was changed.
- Linting has been run when source code was changed.
- Errors and warnings have been resolved or explicitly identified as out of scope.
- Tests and type checks have passed, where applicable.
- Documentation has been updated for affected areas.
- The impact is explained: what changed, where, and why.
- Follow-up actions are listed if anything was intentionally left undone.

## General Coding Principles

- Code should be self-contained.
- Avoid comments wherever possible.
- Use clear, descriptive variable and function names.
- Structure code so its purpose is obvious.
- Add comments only as a last resort (for example, to explain a non-obvious workaround or a complex algorithm that cannot be simplified).
- If code needs a comment to be understood, refactor it first.

## ChatGDB Agent Workflow

The ChatGDB application project and its project documents are in the ChatGDB subdirectory.

- ChatGDB/FUNCTIONAL REQUIREMENTS.md contains current requirements and may change.
- ChatGDB/DEVELOPING PLAN.md describes the current development focus; for now, that is the Database Service.
- ChatGDB/ARCHITECTURE.md describes proposed service boundaries and interactions.
- Consult these documents when relevant. Treat them as evolving context, prioritize the user's current request, and flag only material conflicts or uncertainties.

### Agent modes

- If the user's prompt explicitly asks to use subagents, follow the subagent pipeline below. Do not silently switch to a single-agent workflow; report if a required subagent cannot be used.
- If the prompt does not ask for subagents, work directly and do not spawn subagents.
- The main agent is the orchestrator. Subagents return their results to it; the orchestrator passes relevant findings to the next stage and produces the final response.

### Direct feature workflow

When subagents were not requested:

1. Understand the request; consult relevant requirements or architecture notes if useful.
2. State the scenario, acceptance criteria, owning service, and files in scope.
3. Describe any required inter-service contract change before implementation.
4. Implement the agreed scope, following ChatGDB/RULES.md.
5. Write or update feature tests, run new and existing tests, and diagnose failures before changing code.
6. Run available build and lint checks; report results and known limitations.

### Subagent feature pipeline

Use this pipeline whenever the user explicitly requests subagents:

1. The orchestrator frames the request and delegates a read-only breakdown to plan-decomposer.
2. The orchestrator reviews the breakdown, resolves scope with the user when required by repository rules, and gives the agreed task and relevant context to implement-feature.
3. After implementation, delegate test creation/updates and test execution to test-writer.
4. Delegate independent read-only reviews to code-reviewer and security-reviewer. These reviews may run in parallel after implementation and tests are ready.
5. The orchestrator reviews all returned findings, resolves needed fixes through the appropriate agent, verifies the final state, and reports changes, tests, build/lint results, and remaining issues.

Do not omit a pipeline stage merely because the task looks small. If a stage does not apply (for example, application tests for documentation-only work), have the responsible subagent state that and why; keep the requested subagent workflow active. Read ChatGDB/RULES.md before implementation when relevant.
