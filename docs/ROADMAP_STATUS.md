# Enterprise Assistant Roadmap Status

## Completed

### v1.0 – v1.3 (Initial Prototype)
- Chat UI, Plugin Navigation, Knowledge Search
- Workflow API Layer (`WorkflowController`) & In-Memory Repositories
- Initial Plugin Dashboard & Metrics

### v2.0.0-p0-security (Track P0 — Security & Stability Hardening)
- Global `[Authorize]` fallback policy & dev-only `DemoAuthenticationHandler`
- Full DOM XSS elimination (`textContent` builders + CSP & security headers)
- `Microsoft.Identity.Web 4.18.0` upgrade (**0 CVEs**, **0 build warnings**)
- Scoped `async` `AssistantOrchestrator` with per-user session isolation & immutable Entra `oid` ownership
- Thread-safe repositories & `ActivityFeedService`, DataAnnotations validation, CSRF token endpoint, rate limiting, `index.html` Linux casing fix

### v2.1.0-p1-ux-refactor (Track P1 — UX/UI Redesign)
- Self-contained responsive CSS design system (zero external CDN)
- Live-verified fixes for all broken interactions (`Clear Session`, `Knowledge Search`, active nav, Activity Feed, Cancel buttons, `/favicon.svg`)
- Full implementation of 6 UX psychology principles (`Smart Defaults`, `Goal Gradient`, `Reciprocity`, `IKEA Effect`, `Loss Aversion`, `Anchoring & Contrast`)

### v2.2.0-p2-architecture (Track P2 — Clean Architecture & Real AI Orchestration)
- Core repository & activity interfaces (DIP)
- Real Semantic Kernel `IChatCompletionService` with conversation history (plus Demo Mode fallback)
- Live `PluginRegistry` + Azure OpenAI health reporting & chronological recent requests sorting
- Aggregated `GET /api/dashboard/summary` endpoint (80% reduction in polling requests)

### v2.3.0-p3-quality (Track P3 — Tests, Docs & Repo Hygiene)
- Comprehensive xUnit + `WebApplicationFactory` integration & isolation test suite
- Complete `README.md`, `docs/ARCHITECTURE.md`, `docs/LEARNING-GUIDE.md`, `docs/DECISIONS-AND-LOG.md`, and `docs/PROMPTS-RECORD.md`
- Consolidated `develop` and `main` branches

### v2.4.0-v2-persistence-azurevm (Track V2 — EF Core Persistence & Azure VM Operations)
- EF Core 8 + SQLite persistent database (`EnterpriseAssistantDbContext`) for Issues, POCs, Weekend Exclusions, Azure VM Actions, and Activity Logs (configurable provider: `Sqlite` default / `InMemory` fallback)
- Full `AzureVmPlugin` (`Status`, `Start`, `Stop`, `Restart`) with `/api/workflow/azure-vm`, conversational chat commands (`start/stop/restart/status vm ...`, `my vms`), live KPI/analytics integration, and pinnable UI workflow form
- Expanded to 13 passing unit & SQLite integration tests

### v2.5.0-ci-migrations-hygiene (CI/CD, Migrations & 5-Branch Isolation)
- GitHub Actions CI (`.github/workflows/ci.yml`), EF Core `InitialCreate` migration (`Migrate()`), and isolated tracks `track/v3-ariba-rag`, `track/v4-sk-tools-teams`, `track/v5-cloud-prod-deploy`.

### v3.0.0-v3-ariba-rag (Track V3 — SAP Ariba Procurement & TF-IDF RAG)
- Approval-gated SAP Ariba Procurement workflow (`AribaPlugin`, `IAribaRepository`, `AddAribaRequisitions` EF migration, `/api/workflow/ariba`, `/api/workflow/ariba/{id}/approve`, UI form, chat commands) and `RagKnowledgeProvider` TF-IDF scoring.

### v4.0.0-v4-sk-tools-teams (Track V4 — Semantic Kernel Auto Tool Calling & Teams Bot)
- `UserScopedEnterpriseTools` exposing 7 `[KernelFunction]` tools (`FunctionChoiceBehavior.Auto()`), `/api/plugins/tools`, and Microsoft Teams Bot Adaptive Card v1.5 adapter (`TeamsBotController`, `AdaptiveCardBuilder`).

### v5.0.0-cloud-prod (Track V5 — Cloud Connectors, Non-Root Container & Bicep IaC)
- Multi-stage non-root `Dockerfile` (`USER app`, verified Linux `index.html` HTTP 200 & `/api/health` in CI) + `.dockerignore`.
- Azure Container Apps Bicep IaC (`infra/main.bicep` + `infra/parameters.example.json`, validated with `az bicep build` in CI) and manual deploy workflow (`.github/workflows/deploy-azure.yml`).
- Configurable EF Core provider switch (`Sqlite`, `SqlServer`, `Npgsql`/`Postgres`, `InMemory`), HTTPS Azure Key Vault hook (`KeyVault:VaultUri`), and approval-gated `ArmAzureVmExecutor` (`POST /api/workflow/azure-vm/{id}/approve`, `approve vm <id>`).

### Consolidated `develop` → `main` (PR #3, 2026-12-07)
- Integrated `track/v3-ariba-rag`, `track/v4-sk-tools-teams`, and `track/v5-cloud-prod-deploy` into `develop` (`579aa62`) with `WorkflowChatHandler` decomposition (`AssistantOrchestrator.cs` at `426` lines).
- Verified locally and in live CI (`47742361379`): Release build `0` warnings, **32/32** tests passing, **0** vulnerable NuGet packages, `az bicep build` + non-root Linux container smoke tests green.

---

## Next Milestones (Pending)
- **Merge PR #3 & Tag `v5.0.0`:** Review and merge `develop` → `main` and publish unified `v5.0.0` GA release.
- **Live Azure Staging Deployment:** Configure GitHub Environment/OIDC secrets (`AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_AD_*`) and trigger `.github/workflows/deploy-azure.yml` (`workflow_dispatch`).
