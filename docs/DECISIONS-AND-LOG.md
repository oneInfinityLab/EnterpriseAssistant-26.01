# EnterpriseAssistant-26.01 — Decisions, Architecture Log & Track Timings

This document records all architectural, security, UX, and engineering decisions made during the autonomous P0–P3 refactor, along with exact per-track timing metrics, so any future developer or AI agent has full context.

---

## Track Execution Timeline

| Track | Scope | Start (IST) | End (IST) | Duration | Release Tag | Status |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **Pre-Work / Audit** | Repo clone, branch topology, static/security/dependency audit, live browser UI audit, `AUDIT-REPORT.md`, Email #1 | 2026-12-06 21:55 | 2026-12-06 22:15 | ~20m | — (`5502c0e`) | Completed |
| **Track 0: Consolidation** | Fast-forward `develop` & `main` to audited baseline, initialize decision & prompt logs | 2026-12-06 22:15 | 2026-12-06 22:16 | 1m | — (`d81a819`) | Completed |
| **Track P0: Security & Stability** | Global auth, dev-only Demo Auth, XSS elimination, NuGet upgrades, per-user sessions & identity, thread-safety, DTO validation, CSRF, headers, `index.html` fix | 2026-12-06 22:16 | 2026-12-06 22:21 | 5m | `v2.0.0-p0-security` | Completed |
| **Track P1: UX/UI Redesign** | Responsive layout, fix all live UI bugs, apply 6 UX psychology principles (`2TlIg3VokY8`), WCAG AA basics, live browser verification | 2026-12-06 22:21 | 2026-12-06 22:29 | 8m | `v2.1.0-p1-ux-refactor` | Completed |
| **Track P2: Architecture & AI** | Core repository interfaces (DIP), real Semantic Kernel chat completion + Demo fallback, live plugin health, sorted recent requests, `/api/dashboard/summary` | 2026-12-06 22:29 | 2026-12-06 22:31 | 2m | `v2.2.0-p2-architecture` | Completed |
| **Track P3: Tests, Docs & Hygiene** | Comprehensive xUnit + `WebApplicationFactory` suite, `README.md`, `ARCHITECTURE.md`, `LEARNING-GUIDE.md`, repo cleanup, final email | 2026-12-06 22:31 | 2026-12-06 22:33 | 2m | `v2.3.0-p3-quality` | Completed |
| **Track V2: Persistence & Azure VM** | EF Core SQLite persistence (`EnterpriseAssistantDbContext` + EF repositories), full `AzureVmPlugin`, `/api/workflow/azure-vm`, chat VM commands, UI promotion with UX principles, 13/13 tests | 2026-12-06 22:36 | 2026-12-06 22:41 | 5m | `v2.4.0-v2-persistence-azurevm` | Completed |
| **Track CI & Branch Isolation** | GitHub Actions CI (`ci.yml`), EF Core `InitialCreate` migration (`Migrate()`), prune 22 legacy merged branches, create isolated `track/v3-ariba-rag`, `track/v4-sk-tools-teams`, `track/v5-cloud-prod-deploy` | 2026-12-06 22:45 | 2026-12-06 22:49 | 4m | `v2.5.0-ci-migrations-hygiene` | Completed |
| **Track V3: Ariba & RAG** | Approval-gated SAP Ariba Procurement workflow, EF migration `AddAribaRequisitions`, UI promotion, TF-IDF `RagKnowledgeProvider` | 2026-12-06 23:05 | 2026-12-06 23:07 | 2m | `v3.0.0-v3-ariba-rag` | Completed |
| **Track V4: SK Tools & Teams** | Semantic Kernel `[KernelFunction]` auto tool calling (`UserScopedEnterpriseTools`), `/api/plugins/tools`, Microsoft Teams Bot Adaptive Card v1.5 adapter | 2026-12-06 23:07 | 2026-12-06 23:09 | 2m | `v4.0.0-v4-sk-tools-teams` | Completed |
| **Track V5: Cloud Prod Deploy** | Non-root `Dockerfile`, Container Apps Bicep IaC (`infra/main.bicep`), EF provider switch (`Sqlite`/`SqlServer`/`Npgsql`), HTTPS Key Vault hook, approval-gated `ArmAzureVmExecutor`, `deploy-azure.yml`, 27/27 tests, 0 CVEs | 2026-12-07 02:07 | 2026-12-07 02:23 | 16m | `v5.0.0-cloud-prod` | Completed |
| **Consolidation (`develop` → `main` PR #3)** | Cherry-picked `AGENTS.md` + `.agents/` across all tracks; merged V3 + V4 + V5 into `develop` (`579aa62`); 32/32 tests, 0 warnings, 0 CVEs, Linux Docker + Bicep CI green (`47742361379`) | 2026-12-07 08:50 | 2026-12-07 08:57 | 7m | PR [#3](https://github.com/oneInfinityLab/EnterpriseAssistant-26.01/pull/3) | Ready to Merge |

---

## Key Decisions Log

### D-001: Branch Consolidation Strategy (2026-12-06)
- **Context:** `main` (`4abccae`) only held `.gitkeep` placeholders from June 11; `develop` (`18aa87a`) was 29 commits behind the tip (`814ec90`) shared by `feature/v1.5-v1.6-ai-workspace-productivity`, `feature/v1.4-operational-insights`, and `feature/plugin-dashboard-v2`.
- **Decision:** Fast-forward `develop` and `main` cleanly to `feature/v1.5-v1.6-ai-workspace-productivity` (preserving 100% of commit history with zero force pushes). Execute P0–P3 on `develop` and fast-forward `main` at each milestone to cut clean GitHub Releases (`v2.0.0-p0-security` through `v2.3.0-p3-quality`).
- **Rationale:** Ensures `main` is always deployable and each GitHub Release points to a verified, tested commit on `main`.

### D-002: UX Psychology Framework Selection (2026-12-06)
- **Context:** User requested refactoring the entire UI/UX using the principles from *"The UX Psychology Behind Apps People Can't Stop Using"* (UX Peak, `https://www.youtube.com/watch?v=2TlIg3VokY8`).
- **Decision:** Adopt all 6 principles ethically across the workspace:
  1. **Smart Defaults** — Pre-fill common choices (`Priority=Medium`, next Saturday for Weekend Exclusion, requester from `/api/user`, clickable prompt chips, chat-to-form handoff).
  2. **Goal Gradient** — Workspace readiness progress bar starting at 50% (Identity & Plugins ready), form completion progress, workflow status stages.
  3. **Reciprocity** — Immediate utility on load (instant Knowledge Search preview + clickable starter actions before asking for form input).
  4. **IKEA Effect** — Pinned workflows, collapsible/tabbed right panel, persisted user preferences in `localStorage`, real user greeting.
  5. **Loss Aversion** — Unsaved-draft guard before clearing/switching forms; clear SLA/priority indicators; actionable inline error banners instead of `alert()`.
  6. **Anchoring & Contrast** — Primary Chat + Guided Action anchor; consolidate 7 competing right-panel cards into 2 focused tabs (**My Work & Insights** + **System & Activity**).
- **Guardrail:** Strictly ethical application — zero dark patterns, fake urgency, or deceptive prompts.

### D-003: Auth & Demo Mode Policy (2026-12-06)
- **Context:** `Program.cs` previously fell back to `DemoAuthenticationHandler` in all environments whenever Entra ID config was blank.
- **Decision:** Require Entra ID configuration in non-Development environments (fail fast at startup). Allow `DemoAuthenticationHandler` strictly when `IsDevelopment()` AND `Auth:AllowDemoMode` is `true` (default `true` in `appsettings.Development.json` / Development only, `false` otherwise). Enforce global `FallbackPolicy = RequireAuthenticatedUser` with `[AllowAnonymous]` only on `GET /api/health`.

### D-004: Isolated 5-Branch Release & Track Strategy (2026-12-06)
- **Context:** User requested that the working V2 baseline remain stable and uninterrupted while future major capabilities (V3 Ariba/RAG, V4 Semantic Kernel Tool Calling/Teams, V5 Live Cloud Connectors/Production Deployment) evolve independently without interfering with releases or builds.
- **Decision:** Prune all 22 legacy merged branches and maintain 5 clean, purpose-built branches:
  1. `main` — Production-ready golden baseline & GitHub Releases (working V2 flow).
  2. `develop` — Integration branch synced with `main`.
  3. `track/v3-ariba-rag` — Isolated track for Ariba Procurement Plugin & RAG Knowledge Search.
  4. `track/v4-sk-tools-teams` — Isolated track for Semantic Kernel `[KernelFunction]` tool calling & Microsoft Teams Bot.
  5. `track/v5-cloud-prod-deploy` — Isolated track for live Azure ARM SDK, Entra ID/Key Vault production config, Dockerfile & IaC deployment.

### D-005: Consolidated V3 + V4 + V5 Integration & 500-Line Module Hygiene (2026-12-07)
- **Context:** After cutting isolated pre-releases `v3.0.0-v3-ariba-rag`, `v4.0.0-v4-sk-tools-teams`, and `v5.0.0-cloud-prod` (all green on CI), integrating all three tracks into `develop` introduced overlapping edits in `Program.cs`, `WorkflowController.cs`, `AssistantOrchestrator.cs`, `DatabaseProviderExtensions.cs`, and `UserScopedEnterpriseTools.cs`.
- **Decision:** Integrate all three tracks sequentially onto `develop` (`579aa62`), extract conversational workflow/VM/Ariba handlers into `WorkflowChatHandler` so `AssistantOrchestrator.cs` remains under the 500-line ceiling (`426` lines), enforce `async` end-to-end in `UserScopedEnterpriseTools.ExecuteAzureVmActionAsync`, and open PR #3 (`develop` → `main`) with full CI verification (`build-test-audit` + `container-and-bicep-verify`).
