# ChatGDB Development Rules

These rules apply to code and technical decisions in this repository. `AGENTS.md` describes the workflow for coding agents; `ARCHITECTURE.md` describes the system structure and service interactions.

## Error Handling

- Never add `try/catch` unless the `catch` block contains explicit recovery logic.
- Empty `catch` blocks and generic fallbacks (`return null`, `return []`, log-and-continue) are forbidden.
- If an error cannot be handled meaningfully, let it propagate.

## Tests and Failures

- Write or update tests for each feature's expected behavior, including relevant failure cases.
- Run the new or updated tests and all existing tests after source changes.
- When a test fails, identify its root cause before changing code; assume production code is wrong until evidence shows otherwise.
- Never weaken assertions, broaden matchers, or add skips/xfails just to make tests pass.
- If a test is genuinely wrong, explain what it tested incorrectly and why the replacement assertion is more accurate.

## File Size

- No code file may exceed 300 lines. Refactor into modules before reaching the limit.
- This limit does not apply to documentation, configuration, or generated files.

## Scope

- Change only files directly required for the task.
- If additional files are needed beyond the stated scope, explain which files and why, then wait for approval.
- Never rename, move, or delete files without explicit instruction.

## APIs and Remote Services

- External API and remote-service calls must be read-only unless the user explicitly requests a write operation.
- For an authorized write operation, perform a dry run first and present the expected result.
- Never perform destructive operations (`DELETE`, `DROP`, overwrite, force-push) without showing the exact command and obtaining confirmation.

## Code Quality and Verification

- Make the smallest safe change and preserve existing style and conventions.
- Prefer clear names and code structure over comments. Add comments only for non-obvious behavior that cannot be made clear through code structure.
- After source changes, run the available build and lint checks, plus the new/updated tests and all existing tests.
- Analyze and report failures, warnings, and checks that could not be run.
