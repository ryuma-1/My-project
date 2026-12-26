# CLAUDE.md

## Workflow

Before starting work on an issue, read `docs/workflow.md`: branches, where to wait for the user's confirmation, what Claude may decide, and when to create issues.

## Agent skills

### Issue tracker

Issues live in this repo's GitHub Issues (ryuma-1/My-project), managed via the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

Default five-role vocabulary: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.

## Coding conventions (Unity)

- Before writing code, read `docs/architecture.md`: roles (Model, Flow, View), where code and data go, one asmdef per screen, how parts communicate (direct calls via DI, R3 observables exposed by Models for change notifications), and JSON definition data.
- Follow `docs/coding-style.md` for naming and formatting (`_camelCase` private fields, explicit `private`, Allman braces). `.editorconfig` enforces most of it in the IDE.
- No coroutines. Write async code with UniTask. Write async tests as `[Test] public async Task` and `await` UniTask calls directly. Use `[UnityTest]` only to wait on Unity yield instructions (e.g. `EnterPlayMode`), and wrap its body with `UniTask.ToCoroutine`. See "テスト" in `docs/coding-style.md`.
- No `async void`.
- Return failures that callers are expected to handle as `Result<TValue, TError>` / `Result<TError>` with a per-operation error enum, not exceptions, `TryXxx`, or null. Throw exceptions only for bugs and broken data. See `docs/error-handling.md`.
- Every `.Forget()` gets an exception handler, e.g. `.Forget(Debug.LogException)`.
- Dependency injection uses VContainer. Things that must survive scene changes are registered in `RootLifetimeScope` (created via `VContainerSettings`); each scene has its own child `LifetimeScope`.
- Project assets live under `Assets/_Project/`.

## Unity Editor access

To read the Editor console, run EditMode tests, or check compile errors, use the `unity-editor-mcp` MCP server (Unity CLI). Setup and tool names: `docs/unity-mcp.md`.
