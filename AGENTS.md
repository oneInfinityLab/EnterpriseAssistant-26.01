# AGENTS.md — Engineering & Architecture Guardrails

## 1. Context Hygiene (L1 Cache Rule)
- **Never bulk-read the codebase.** Before editing, inspect only the exact target files, their direct type interfaces, and relevant tests.
- If a task spans more than 3 files, run the `scout-context` skill first to map symbol definitions before modifying code.
- When designing, auditing, or modifying any UI/UX flow, run the `ux-psychology` skill first.

## 2. Module & Architecture Boundaries
- **500-Line Ceiling:** Keep every module/file under 500 lines. If a change pushes a file past 500 lines, split it into cohesive sub-modules with explicit exports first.
- **Explicit Edge Contracts:** All module boundaries, APIs, and cross-service payloads must use strict C# DTOs/records with DataAnnotations (or strict TypeScript/Zod schemas where applicable)—no `dynamic`, `object`, or implicit runtime shapes.
- **Zero Hidden Global State:** Pass dependencies and configuration explicitly via constructors or DI interfaces. Avoid mutable unsynchronized static/singleton state.

## 3. Verification Harness (Definition of Done)
Do not consider any task complete until all automated checks pass locally:
- **Typecheck / Build:** `dotnet build EnterpriseAssistant.sln --configuration Release --nologo`
- **Unit & Integration Tests:** `dotnet test EnterpriseAssistant.sln --configuration Release --no-build --nologo`
- **Contract / Security Vulnerability Gate:** `dotnet list EnterpriseAssistant.sln package --vulnerable --include-transitive`
- **UI / E2E Smoke (if UI touched):** `dotnet run --project src/EnterpriseAssistant.Web/EnterpriseAssistant.Web.csproj` (verify `/` loads with 0 console errors and 0 404s)

## 4. Live Tooling & MCP
- Query live database schemas, logs, and API docs via configured MCP servers rather than guessing field names or error formats.
