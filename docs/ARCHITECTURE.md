# EnterpriseAssistant-26.01 — Architecture Overview

## 1. Solution Structure & Clean Layering

```text
EnterpriseAssistant.sln
├── src/
│   ├── EnterpriseAssistant.Core            # Domain models, DTOs (with DataAnnotations), interfaces (IAssistantOrchestrator, IPlugin, IIssueRepository, IPocRepository, IWeekendExclusionRepository, IActivityFeedService, IConversationMemoryService, IKnowledgeProvider)
│   ├── EnterpriseAssistant.Infrastructure  # Concrete adapters: Azure OpenAI / KernelFactory, Entra ID UserContextService, thread-safe InMemory repositories, InMemoryConversationService, MockKnowledgeProvider
│   ├── EnterpriseAssistant.Plugins         # Enterprise workflow plugins (IssuePlugin, PocPlugin, WeekendExclusionPlugin, KnowledgeSearchPlugin, plus V2/V3 placeholders AzureVmPlugin, AribaPlugin) depending ONLY on Core interfaces
│   └── EnterpriseAssistant.Web             # ASP.NET Core host, API controllers, AssistantOrchestrator, DashboardService, PluginRegistry, and self-contained vanilla JS/CSS frontend (wwwroot/)
└── tests/
    └── EnterpriseAssistant.Tests           # Unit & WebApplicationFactory integration tests
```

## 2. Security Architecture
- **Authentication:** Microsoft Entra ID (`Microsoft.Identity.Web 4.18.0`) in all non-Development environments (fail-fast startup check). `DemoAuthenticationHandler` is strictly restricted to `Development` + `Auth:AllowDemoMode`.
- **Authorization:** Global `FallbackPolicy` (`RequireAuthenticatedUser()`). Only `GET /api/health` is `[AllowAnonymous]`.
- **Identity & Isolation:** `UserContextService` normalizes Entra v1/v2 claims (`oid` → `NameIdentifier` → `sub`; `email` → `preferred_username` → `upn`). `AssistantOrchestrator` is `Scoped` and namespaces conversation sessions as `{UserId}:{SessionId}`. Workflow records are keyed by immutable `UserId`.
- **Browser Hardening:** Zero external CDN dependencies, zero `innerHTML` with untrusted data, strict `Content-Security-Policy`, `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy`, `Permissions-Policy`, HSTS/HTTPS redirection in non-Dev, CSRF token endpoint (`/api/antiforgery/token`), and fixed-window rate limiting (`ApiPolicy`).

## 3. Orchestration Pipeline (`AssistantOrchestrator`)
1. Normalize authenticated `ClaimsPrincipal` via `IUserContextService` and build per-user `scopedSessionId`.
2. Persist user turn to `IConversationMemoryService`.
3. Route explicit workflow commands (`"my issues"`, `"my pocs"`, `"my weekend"`, `"create issue/poc/weekend ..."`) or knowledge search queries (`KnowledgeSearchPlugin`).
4. For general queries:
   - If Azure OpenAI is configured: invoke Semantic Kernel `IChatCompletionService` with an enterprise system prompt + last 10 conversation turns.
   - Otherwise: return a helpful Demo Mode guidance response.
5. Persist assistant turn and return structured `ChatResponse` (logging any unexpected exception server-side without leaking internals).

## 4. API Surface
| Endpoint | Auth | Purpose |
| :--- | :--- | :--- |
| `GET /api/health` | Anonymous | Liveness probe |
| `GET /api/user` | Authenticated | Current user context, environment, auth scheme |
| `GET /api/antiforgery/token` | Authenticated | CSRF token for SPA mutations |
| `POST /api/chat` | Authenticated + Rate-Limited | Conversational copilot & workflow commands |
| `DELETE /api/chat/session/{sessionId}` | Authenticated + Rate-Limited | Clear user's conversation session |
| `POST /api/workflow/{issue\|poc\|weekend}` | Authenticated + Rate-Limited | Create workflow record (`201 Created`) + record activity |
| `GET /api/dashboard/summary` | Authenticated | Aggregated metrics, analytics, chronological recent requests, live plugin health, and activity feed |
| `GET /api/dashboard/{metrics\|recent-requests\|activity-feed\|plugin-health\|workflow-analytics}` | Authenticated | Individual dashboard endpoints (retained for compatibility) |
