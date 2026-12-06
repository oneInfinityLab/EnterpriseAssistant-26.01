# EnterpriseAssistant-26.01 — Comprehensive Security, UX/UI, Architecture & Code Audit

**Audit Date:** 2026-12-06  
**Repository:** `oneInfinityLab/EnterpriseAssistant-26.01`  
**Audited Commit:** `814ec90` (`feature/v1.5-v1.6-ai-workspace-productivity`, also tip of `feature/v1.4-operational-insights` and `feature/plugin-dashboard-v2`)  
**Baseline Compared:** `develop` (`18aa87a`) and `main` (`4abccae`)  
**Audit Scope:** Static code review, security & dependency scan, build/test verification, live browser UI/UX inspection (`http://localhost:5099` at `1280×800` and `768×800`), and UX psychology alignment against *"The UX Psychology Behind Apps People Can't Stop Using"* (UX Peak, `2TlIg3VokY8`).

---

## 1. Executive Summary

`EnterpriseAssistant-26.01` builds cleanly on `.NET 8` (`0 errors`, `1 warning`) and demonstrates a working end-to-end local demo for conversational and form-based workflow submission (Issues, POCs, Weekend Exclusions) with an operational dashboard. However, it is **not ready for production or multi-user enterprise deployment** in its current state.

### Key Metrics at a Glance
| Area | Status | Summary |
| :--- | :--- | :--- |
| **Security** | **Critical Risk** | 4 Critical, 4 High, 5 Medium findings (unauthenticated APIs, stored/reflected DOM XSS, hardcoded `"Demo User"` impersonation, unconditional Demo Auth fallback, 5 vulnerable transitive NuGet packages). |
| **UX / UI** | **Needs Full Refactor** | 6 broken/no-op interactions verified live, severe responsive breakage at 768px, double-spaced chat rendering bug, zero form `<label>` accessibility, and minimal alignment with UX psychology principles. |
| **Architecture & Reliability** | **High Risk** | Singleton thread-safety bugs, global shared `_sessionId`, `new HttpClient()` socket exhaustion, sync-over-async calls, stubbed Semantic Kernel completion, and Linux case-sensitivity crash (`Index.html` vs `index.html`). |
| **Tests & Docs** | **Critical Gap** | Only **1 unit test** (`HealthControllerTests`) across the entire solution; `README.md` (2 lines) and `docs/ARCHITECTURE.md` (1 line) are effectively empty. |

---

## 2. Branch Topology & `develop` vs. Latest Feature Branch Comparison

The repository currently has **24 remote branches** with significant branch sprawl:

| Branch | Commit | Date | State |
| :--- | :--- | :--- | :--- |
| `main` | `4abccae` | 2026-06-11 | Skeleton only (`.gitkeep` placeholders + empty plugin stubs). |
| `EnterpriseAssistant-26.6.1` | `8a7ec00` | 2026-06-17 | Early v1 foundation snapshot. |
| `develop` | `18aa87a` | 2026-06-20 | Working v1 demo (basic chat + plugins, no dashboard or workflow APIs). |
| `feature/v1.5-v1.6-ai-workspace-productivity` | `814ec90` | 2026-06-21 | **Latest codebase** (strict descendant of `develop` and `main`). |
| `feature/v1.4-operational-insights` | `814ec90` | 2026-06-21 | Points to the exact same commit `814ec90`. |
| `feature/plugin-dashboard-v2` | `814ec90` | 2026-06-21 | Points to the exact same commit `814ec90`. |

**Diff (`develop` → `814ec90`):** **29 commits**, **35 files changed**, **+2,601 / -59 lines**. All commits in `develop` are present in `814ec90`.  
Major additions since `develop`: `WorkflowController`, `DashboardController`, `DashboardService`, `ActivityFeedService`, conversational workflow execution & history retrieval in `AssistantOrchestrator`, and the right-hand operational dashboard UI.

**Recommendation:** Consolidate active work into `develop`/`main` via PRs and prune merged/redundant feature branches (`plugin-dashboard-v2`, `v1.4-operational-insights`, etc.) before starting the refactor.

---

## 3. Security Audit Findings

### Critical

#### SEC-01: Unauthenticated Chat and Dashboard Endpoints
- **Location:** `src/EnterpriseAssistant.Web/Controllers/ChatController.cs:6-25`, `src/EnterpriseAssistant.Web/Controllers/DashboardController.cs:17-115`
- **Issue:** Neither `ChatController` (`POST /api/chat`) nor `DashboardController` (`GET /api/dashboard/*`) has an `[Authorize]` attribute (unlike `WorkflowController` and `UserController`). `ChatController` is also missing `[ApiController]`.
- **Impact:** Any unauthenticated caller can execute conversational workflows (creating Issues, POCs, Weekend Exclusions), retrieve workflow history (`"my issues"`), and read all organizational metrics, recent request titles/IDs, and activity logs.
- **Remediation:** Apply `[Authorize]` globally via `FallbackPolicy` (with explicit `[AllowAnonymous]` only on `/api/health` if needed) and add `[ApiController]` to `ChatController`.

#### SEC-02: Stored & Reflected DOM Cross-Site Scripting (XSS)
- **Location:** `src/EnterpriseAssistant.Web/wwwroot/js/app.js:77-81, 99-103, 206-215, 291-300, 401-418, 473-474, 501-513, 582-594, 668-672, 712-737`
- **Issue:** User-controlled strings (chat messages, Issue/POC/Weekend titles, customer names, change requests) and backend/LLM responses are interpolated directly into `innerHTML` without HTML escaping or sanitization.
- **Impact:**
  - **Stored XSS across all users:** Submitting a workflow title containing HTML/JS causes `loadRecentRequests()` (`app.js:582-594`) to execute arbitrary script in every user's browser on every 15-second dashboard poll.
  - **Reflected/LLM XSS:** Any chat input or prompt-injected LLM output executes directly in the DOM.
- **Remediation:** Replace all `innerHTML` usage with `document.createElement()` + `textContent`. If Markdown rendering is added for assistant messages, sanitize with DOMPurify and enforce a strict Content-Security-Policy (CSP).

#### SEC-03: Hardcoded `"Demo User"` Impersonation & Cross-User Data Leakage
- **Location:** `src/EnterpriseAssistant.Web/Services/AssistantOrchestrator.cs:25, 62, 467-474, 527-534, 586-593, 625-632, 673-680, 721-728`
- **Issue:**
  1. Every chat workflow creation and retrieval method constructs a hardcoded `new ClaimsPrincipal(... ClaimTypes.Name, "Demo User")` instead of using the authenticated request user.
  2. `AssistantOrchestrator` is registered as a **Singleton** (`Program.cs:37`) and initializes one `_sessionId = Guid.NewGuid().ToString()` at startup. All users share one conversation memory bucket.
- **Impact:** Even with Microsoft Entra ID enabled, all chat users impersonate `"Demo User"`, can read each other's issues/POCs/exclusions via `"my issues"` / `"my pocs"`, and share a single conversation history.
- **Remediation:** Pass `ClaimsPrincipal` (and a per-user/per-chat `sessionId`) into `IAssistantOrchestrator.ProcessMessageAsync(string message, string sessionId, ClaimsPrincipal user, CancellationToken ct)` and change `AssistantOrchestrator` to `Scoped`.

#### SEC-04: Unconditional Demo Authentication Fallback in All Environments
- **Location:** `src/EnterpriseAssistant.Web/Program.cs:10-26, 94-118`
- **Issue:** If `AzureAd:Instance`, `TenantId`, or `ClientId` is empty or misconfigured, the app silently falls back to `DemoAuthenticationHandler`, automatically authenticating every request as `Demo User` (`demo-user`, `demo@local`) — even when `ASPNETCORE_ENVIRONMENT=Production`.
- **Impact:** A configuration omission in staging/production silently disables authentication across the entire app.
- **Remediation:** Restrict `DemoAuthenticationHandler` strictly to `builder.Environment.IsDevelopment()` AND an explicit `Auth:AllowDemoMode=true` flag. Fail fast at startup in non-Development environments if Entra ID config is incomplete.

---

### High

#### SEC-05: Vulnerable Transitive NuGet Packages (2 High, 5 Moderate, 1 Low)
- **Location:** `src/EnterpriseAssistant.Web/EnterpriseAssistant.Web.csproj:11` (`Microsoft.Identity.Web` `2.13.3`)
- **Findings from `dotnet list package --vulnerable --include-transitive`:**
  - `Azure.Identity 1.3.0` — **High** (`GHSA-5mfx-4wcx-rv27`), **Moderate** (`GHSA-m5vv-6r4h-3vj9`, `GHSA-wvxc-855f-jvrv`)
  - `System.Formats.Asn1 7.0.0` — **High** (`GHSA-447r-wph3-92pm`)
  - `Microsoft.IdentityModel.JsonWebTokens 6.32.0` — **Moderate** (`GHSA-59j7-ghrg-fj52`)
  - `System.IdentityModel.Tokens.Jwt 6.32.0` — **Moderate** (`GHSA-59j7-ghrg-fj52`)
  - `Microsoft.Identity.Client 4.55.0` — **Moderate** (`GHSA-m5vv-6r4h-3vj9`), **Low** (`GHSA-x674-v45j-fwxw`)
- **Remediation:** Upgrade `Microsoft.Identity.Web` to the latest `3.x` release and re-run `dotnet list package --vulnerable --include-transitive`.

#### SEC-06: Wildcard CORS Policy (`AllowAnyOrigin`)
- **Location:** `src/EnterpriseAssistant.Web/Program.cs:54-63, 80`
- **Issue:** `AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()` is enabled globally.
- **Remediation:** Remove CORS if the UI is same-origin, or restrict `WithOrigins(...)` to explicit allowlisted origins from configuration.

#### SEC-07: Unauthenticated Swagger UI Exposed in Production
- **Location:** `src/EnterpriseAssistant.Web/Program.cs:81-82`
- **Issue:** `app.UseSwagger()` and `app.UseSwaggerUI()` run unconditionally (not gated by `app.Environment.IsDevelopment()`) and are registered *before* `UseAuthentication()`/`UseAuthorization()`.
- **Remediation:** Gate Swagger behind `if (app.Environment.IsDevelopment())`.

#### SEC-08: Missing Input Validation & Anti-Forgery (CSRF) Protection
- **Location:** `src/EnterpriseAssistant.Core/Models/IssueRequest.cs`, `PocRequest.cs`, `WeekendExclusionRequest.cs`, `WorkflowController.cs`
- **Issue:** Request DTOs have zero DataAnnotations (`[Required]`, `[StringLength]`, enum/allowlist for `Priority`, valid `DateOnly` for `WeekendDate`). Additionally, because OpenIdConnect uses cookie authentication, state-changing `POST` endpoints (`/api/chat`, `/api/workflow/*`) lack CSRF/antiforgery validation (`UseAntiforgery` or bearer-token auth).
- **Remediation:** Add DataAnnotations / FluentValidation to all DTOs (including max message length on `ChatRequestDto`) and implement CSRF protection (or SPA token-based auth).

---

### Medium

#### SEC-09: Internal Exception Details Leaked to Client
- **Location:** `src/EnterpriseAssistant.Web/Services/AssistantOrchestrator.cs:145-156`
- **Issue:** `ex.Message` is returned directly in the chat response and stored in shared conversation memory.
- **Remediation:** Log full exceptions server-side via `ILogger`, return a generic correlation-ID error message, and configure `app.UseExceptionHandler()` with RFC 7807 `ProblemDetails`.

#### SEC-10: Missing Transport & Browser Security Headers and Rate Limiting
- **Location:** `src/EnterpriseAssistant.Web/Program.cs`
- **Issue:** No `UseHttpsRedirection()`, no `UseHsts()`, no security headers (`Content-Security-Policy`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`), and no rate limiting (`AddRateLimiter`) on AI/chat endpoints.
- **Remediation:** Add HTTPS redirection, HSTS (non-dev), security headers middleware, and per-user rate limiting on `/api/chat` and `/api/workflow/*`.

#### SEC-11: Ownership Keyed by Mutable Display Name Instead of Immutable User ID
- **Location:** `src/EnterpriseAssistant.Plugins/IssuePlugin.cs:46, 57`, `PocPlugin.cs:44, 55`, `WeekendExclusionPlugin.cs:46, 52`
- **Issue:** Records are attributed and filtered by `userContext.UserName` instead of `userContext.UserId` (Entra ID `oid`/`sub`). Two users with the same display name collide, and a name change orphans records.
- **Remediation:** Key ownership by `UserId` (`oid`) and store `DisplayName` separately for display.

#### SEC-12: Entra ID v2 Email Claim Fallback Missing
- **Location:** `src/EnterpriseAssistant.Infrastructure/Authentication/UserContextService.cs:38-39`
- **Issue:** Only checks `ClaimTypes.Email` and `"email"`. Microsoft Entra ID v2 tokens frequently populate `"preferred_username"` or `"upn"` instead of `"email"`.
- **Remediation:** Fall back to `"preferred_username"` and `"upn"`.

#### SEC-13: External CDN Asset Without Subresource Integrity (SRI)
- **Location:** `src/EnterpriseAssistant.Web/wwwroot/Index.html:9`
- **Issue:** Bootstrap 5.3.7 CSS is loaded from `cdn.jsdelivr.net` without `integrity` and `crossorigin="anonymous"` attributes.
- **Remediation:** Add SRI hash + `crossorigin="anonymous"`, or bundle CSS locally.

*(Note: Git history scan confirmed no live API keys or secrets have been committed in `appsettings.json`, and `appsettings.Development.json` is properly listed in `.gitignore`.)*

---

## 4. UX & UI Audit (Live Browser + Static Code)

### 4.1 Live-Verified Functional Bugs
1. **"Clear Session" button is a complete no-op** (`Index.html:73-76`) — No event listener exists in `app.js`, and there is no backend endpoint to clear conversation memory.
2. **"Knowledge Search" sidebar button is a no-op** (`app.js:45-50`) — Calls `sendMessage()` without populating `input.value`, so clicking it with an empty input silently returns early.
3. **Sidebar active state never updates** (`Index.html:25`) — `Chat Assistant` remains `.active` even when `Raise Issue`, `Request POC`, or `Weekend Exclusions` is open.
4. **Assistant Activity feed stays empty for form submissions** (`WorkflowController.cs` vs `app.js:462-477, 608-631`) — `WorkflowController` never writes to `ActivityFeedService`. Client-side `logPluginActivity()` prepends items temporarily, then `loadActivityFeed()` wipes `#activityLog` every 15 seconds with `[]`.
5. **No Cancel/Close button on workflow forms** (`Index.html:98-181`) — Once opened, users must submit or click `Chat Assistant` to escape.
6. **Inconsistent form error handling & cleanup** (`app.js:272-289, 381-443`) — `submitPoc` and `submitWeekendExclusion` do not check `response.ok`, and `submitWeekendExclusion` forgets to reset `#applicationName`.
7. **Chat creation doesn't refresh dashboard immediately** (`app.js:70-122`) — Creating an issue via chat does not call `refreshDashboard()`, forcing a wait of up to 15 seconds.
8. **Console 404 error** — `GET /favicon.ico` returns `404 Not Found`.

### 4.2 Visual, Layout & Accessibility Lapses
- **Double line-spacing bug in assistant bubbles**: `site.css:98` sets `white-space: pre-line` while `app.js:101` *also* replaces `\n` with `<br>`, doubling every line break so short replies fill the entire viewport height.
- **Unresponsive layout (`768×800` verified)**: Fixed `260px` left sidebar + `320px` right panel (`580px` total) with zero `@media` queries crushes the center chat pane to ~250px, causes header text/button collisions, and stretches `.status-badge` pills into tall green squares when plugin names wrap (`align-items: center` missing on `.plugin-health li`).
- **Identity & chrome clutter**: `"Enterprise Assistant"` is duplicated in both sidebar and topbar; `"Demo User"` and `"DEV"` are hardcoded (never calling `/api/user`); `"Hello Dikshant 👋"` is hardcoded in both `Index.html:84` and `AssistantOrchestrator.cs:199`.
- **Chat ergonomics**: User messages render as 100%-wide left-aligned blue bars instead of right-aligned/fit-content bubbles; opening a workflow form squeezes and clips the chat above it.
- **Empty states & raw GUIDs**: Empty widgets render blank white boxes with no guidance; raw 36-character GUIDs (`6f56f9e3-0409-...`) clutter chat cards and Recent Requests.
- **Accessibility gaps**: Zero `<label>` elements on any form control (placeholders only; priority dropdown just shows `"Low"` with no label), native `alert()` dialogs for validation/errors, no loading/disabled states on submit buttons (risk of duplicate submissions), and no `aria-live="polite"` region for incoming assistant messages.

### 4.3 Alignment Against the 6 UX Psychology Principles (`2TlIg3VokY8`)

Evaluated against *"The UX Psychology Behind Apps People Can't Stop Using"* (UX Peak):

| Principle | Current State in `EnterpriseAssistant-26.01` | Refactor Direction |
| :--- | :--- | :--- |
| **1. Smart Defaults** *(Reduce decision fatigue; shift from creating from scratch to scanning & adjusting)* | All 3 workflow forms open completely blank; `Priority` defaults to `"Low"` (first `<option>`) instead of `"Medium"`; `Weekend Date` has no default upcoming weekend; chat input is a blank `"Ask something..."` box with no prompt starters. | Pre-select `Priority = Medium`, default `Weekend Date` to the next Saturday, pre-fill requester/department from `/api/user`, auto-populate form fields from recent chat context when switching from chat to a form, and provide clickable prompt chips (e.g., *"Check my open issues"*, *"Search VPN policy"*). |
| **2. Goal Gradient Effect** *(Never start at 0%; show momentum & proximity to completion)* | Every dashboard metric starts at `0`, Recent Requests and Activity Feed are blank boxes, and multi-field forms show no completion progress or confirmation timeline. | Show a workspace readiness/onboarding progress indicator that starts partially complete (e.g., *"2 of 4 ready: Identity verified ✓, Plugins active ✓ — Run your first search or workflow"*), add step/field-completion feedback on forms, and show clear workflow lifecycle stages (`Submitted → In Review → Resolved`) instead of a static `"Open"` string. |
| **3. Reciprocity** *(Deliver immediate value before asking for effort/friction)* | Clicking `Knowledge Search` does nothing; `Azure VM` and `Ariba` buttons return dead-end demo text; users must guess exact syntax (`"create issue ..."`, `"my issues"`) to get value. | Deliver immediate utility on first load: interactive quick-action cards, live instant knowledge search preview, and guided conversational suggestions that show real results on the first click before asking users to fill out detailed forms. |
| **4. The IKEA Effect** *(Build investment & ownership through light personalization)* | Completely static, one-size-fits-all layout with hardcoded `"Hello Dikshant"` and fixed right-panel cards. | Let users personalize their workspace: pin favorite workflows/quick prompts, collapse/reorder right-panel widgets, save reusable workflow templates (e.g., recurring Weekend Exclusion apps), and greet by actual Entra ID display name. |
| **5. Loss Aversion** *(Frame around concrete operational risk/impact, not passive text)* | Validation uses generic `alert()` popups; switching away from a partially filled form (`resetToChatMode()`, `app.js:140-146`) **silently wipes all unsaved form inputs** with zero warning! | Warn before discarding unsaved form drafts (*"You have unsaved changes in Raise Issue — discard or keep editing?"*), highlight high-priority/SLA-at-risk issues and approaching weekend change-freeze cutoffs clearly, and replace passive error alerts with actionable inline recovery banners. |
| **6. Anchoring & Contrast** *(Control what the user sees first as a visual/decision anchor)* | 7 competing cards stacked in the right panel with equal visual weight (`Workflow Metrics`, `Plugin Health`, `Workflow Analytics`, `Recent Requests`, `Conversation Memory`, `System Status`, `Assistant Activity`), drowning out primary actions. | Establish a clear visual hierarchy: make the primary Chat + Guided Action workspace the anchor, consolidate the 7 right-panel cards into 2–3 high-signal collapsible tabs/cards (e.g., **My Active Work** with priority contrast + **System Health**), and visually differentiate primary vs. secondary actions. |

*(Ethical guardrail: All 6 principles should be applied strictly to reduce friction, clarify choices, and protect users from data loss — never for fake urgency or dark patterns.)*

---

## 5. Architecture, Code Quality & Reliability Audit

1. **Socket Exhaustion in `KernelFactory` (`src/EnterpriseAssistant.Infrastructure/AI/KernelFactory.cs:31`)** — Instantiates `new HttpClient()` on every `CreateKernel()` call. Should use `IHttpClientFactory` or register `Kernel` cleanly via DI.
2. **Semantic Kernel Chat Completion Is Still a Stub (`AssistantOrchestrator.cs:799-808`)** — `InvokeKernelChatCompletion()` never calls Azure OpenAI; it returns `$"Assistant (via Semantic Kernel) received: {message}"`.
3. **Sync-over-Async Blocking (`AssistantOrchestrator.cs:86, 108, 120, 137, 149, 266`)** — Uses `.GetAwaiter().GetResult()` and `.Result` across the pipeline because `IAssistantOrchestrator.ProcessMessage` is synchronous. Convert the entire interface and controller chain to `async Task<ChatResponse>`.
4. **Thread-Unsafe Singleton Collections (`ActivityFeedService.cs:15-50`, `InMemoryIssueRepository.cs:14-59`, `InMemoryPocRepository.cs`, `InMemoryWeekendExclusionRepository.cs`)** — Plain `List<T>` mutated concurrently in Singleton services with no locking or `ConcurrentQueue`/`ConcurrentDictionary`.
5. **Cross-Platform Crash Bug (`Program.cs:89` vs `wwwroot/Index.html`)** — `MapFallbackToFile("index.html")` uses lowercase `i`, while the file on disk is `Index.html` (capital `I`). Works on Windows; fails with 404 on Linux containers/Azure App Service.
6. **Routing Shadowing & Dead Code (`AssistantOrchestrator.cs`)**:
   - Line 98: `var discoveredPlugin = DiscoverPlugin(message);` is computed and ignored.
   - Line 116: `AttemptKnowledgeSearch(message)` is unreachable for `"issue"`, `"poc"`, `"weekend"` because `AttemptPluginRouting` intercepts them first.
   - Line 407: `ExecutePlugin(string pluginName)` is never called.
   - `AribaPlugin.cs` and `AzureVmPlugin.cs` are empty global-namespace classes (`public class AribaPlugin{}`) not implementing `IPlugin`.
   - `EnterpriseAssistant.Web.csproj:8` contains leftover `<None Remove="Services\AssistantOrchestrator.zip" />`.
7. **Layering / DIP Violation (`src/EnterpriseAssistant.Plugins/`)** — Plugins directly depend on concrete `InMemory*Repository` classes in `Infrastructure` instead of repository interfaces in `Core`.
8. **Dashboard Inaccuracies & Polling Overhead (`DashboardService.cs:70-161`, `app.js:792-794`)**:
   - `GetPluginHealth()` returns 4 hardcoded `"Healthy"` entries rather than inspecting `PluginRegistry` or live dependencies.
   - `GetRecentRequests()` concatenates Issues + POCs + Weekends in type order and calls `TakeLast(10)` instead of sorting by `CreatedAt` descending.
   - Frontend polls all 5 endpoints every 15 seconds unconditionally (even in background tabs); consider a single aggregated `/api/dashboard/summary` endpoint or SignalR/SSE with visibility-aware polling.
9. **Compiler Warning (`CS8618`)** — `WeekendExclusionRequest.ApplicationName` (`src/EnterpriseAssistant.Core/Models/WeekendExclusionRequest.cs:13`) is non-nullable and uninitialized (also mixes `set` with `init`).
10. **Testing & Documentation Deficit** — Only 1 test (`HealthControllerTests.Get_ReturnsHealthyStatus`) exists. Zero tests cover `AssistantOrchestrator`, `WorkflowController`, `DashboardService`, plugins, auth, or repositories. `README.md` and `docs/ARCHITECTURE.md` are stubs.

---

## 6. Prioritized Refactor Roadmap

### P0 — Security & Stability Blockers (Do First)
- [ ] Enforce global `[Authorize]` fallback policy; guard `DemoAuthenticationHandler` and Swagger behind `IsDevelopment()`.
- [ ] Fix all DOM XSS sinks in `app.js` (replace `innerHTML` with `textContent` / safe DOM builders) and add CSP + security headers.
- [ ] Propagate real `ClaimsPrincipal` and per-user `sessionId` into a `Scoped` `async` `AssistantOrchestrator`; key workflow ownership by `UserId` (`oid`).
- [ ] Upgrade `Microsoft.Identity.Web` to `3.x` to resolve all 5 vulnerable transitive NuGet packages.
- [ ] Fix thread safety in repositories and `ActivityFeedService`, fix `KernelFactory` `HttpClient` usage, and rename `Index.html` → `index.html`.
- [ ] Add DataAnnotations validation to all request DTOs, restrict CORS, and add CSRF protection.

### P1 — UX/UI Overhaul (Guided by the 6 UX Psychology Principles)
- [ ] Rebuild the shell with a responsive layout (collapsible sidebar + tabbed/drawer right panel that works cleanly from mobile/768px to desktop).
- [ ] Fix all broken controls (`Clear Session`, `Knowledge Search`, active nav state, form Cancel buttons, unified Activity Feed, double-spaced chat bubbles, `/favicon.ico`, live `/api/user` display).
- [ ] Apply **Smart Defaults**, **Goal Gradient** (onboarding/workflow progress), **Reciprocity** (instant prompt chips & live knowledge preview), **IKEA Effect** (pinned workflows & user preferences), **Loss Aversion** (unsaved-draft guards & SLA/priority cues), and **Anchoring** (clean 2–3 card hierarchy).
- [ ] Bring UI to WCAG AA basics: proper `<label>` elements, inline validation/toasts (replacing `alert()`), button loading states, keyboard navigation, and `aria-live` chat announcements.

### P2 — Architecture, Real AI Integration & Operational Readiness
- [ ] Wire real Semantic Kernel chat completion + function calling in `AssistantOrchestrator` (removing dead/shadowed routing code).
- [ ] Introduce repository interfaces in `Core` (decoupling `Plugins` from `Infrastructure`) and prepare persistence layer (EF Core / PostgreSQL or Azure SQL).
- [ ] Replace hardcoded `GetPluginHealth()` with real health checks; sort `GetRecentRequests()` by `CreatedDate` descending; consolidate dashboard polling.

### P3 — Quality, Tests & Repo Hygiene
- [ ] Add unit & integration test suites (`WebApplicationFactory`) covering auth, chat routing, workflow validation, XSS/escaping, and dashboard aggregation.
- [ ] Resolve `CS8618` warning, remove `.csproj` zip reference and unused `.gitkeep` files, update `README.md` and `docs/ARCHITECTURE.md`, and consolidate git branches.
