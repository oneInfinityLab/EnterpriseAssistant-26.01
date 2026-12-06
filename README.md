# EnterpriseAssistant-26.01

An enterprise AI operations copilot built with **ASP.NET Core (.NET 8)**, **Microsoft Semantic Kernel**, **Azure OpenAI**, and **Microsoft Entra ID**.

It unifies conversational AI, enterprise knowledge search, structured operational workflows (**Raise Issue**, **Request POC**, **Weekend Exclusions**), and a live operational insights dashboard inside a secure, responsive web workspace.

---

## Key Capabilities
- **Conversational Copilot & Knowledge Search**: Query enterprise runbooks and policies or trigger workflows directly from chat (`"search issue"`, `"create issue VPN timeout"`, `"my issues"`).
- **Structured Enterprise Workflows**: Dedicated forms with smart defaults, inline validation, unsaved-draft protection, and live status tracking.
- **UX Psychology-Driven Interface**: Built ethically around 6 UX psychology principles (*Smart Defaults*, *Goal Gradient*, *Reciprocity*, *IKEA Effect*, *Loss Aversion*, *Anchoring & Contrast*) with full responsive layout (`1280px` → `768px` → mobile) and WCAG AA form accessibility.
- **Secure by Default**:
  - Global `[Authorize]` fallback policy (Entra ID required outside Development; Demo Auth strictly dev-only).
  - Zero DOM XSS sinks (`textContent` DOM builders only) + strict Content-Security-Policy & security headers.
  - Per-user scoped conversation sessions and immutable Entra `oid`/`sub` record ownership.
  - Zero vulnerable NuGet packages (`Microsoft.Identity.Web 4.18.0`).
  - Rate limiting, CSRF token endpoint, DataAnnotations DTO validation, and RFC 7807 `ProblemDetails`.

---

## Quick Start (Local Development)

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/) (or newer, e.g., .NET 10 SDK with .NET 8 targeting pack)

### Run Locally
```bash
dotnet build EnterpriseAssistant.sln
dotnet test EnterpriseAssistant.sln
dotnet run --project src/EnterpriseAssistant.Web/EnterpriseAssistant.Web.csproj
```
Open the URL shown in the console (e.g., `http://localhost:5000` or `https://localhost:5001`).

In **Development** mode with empty `AzureAd` and `AzureOpenAI` settings, the app runs safely in **Local Demo Mode** (`Demo User`) so you can explore every workflow immediately.

### Production Configuration
Set the following via environment variables, Azure Key Vault, or `appsettings.Production.json`:
```json
{
  "AzureAd": {
    "Instance": "https://login.microsoftonline.com/",
    "TenantId": "<your-tenant-id>",
    "ClientId": "<your-client-id>",
    "CallbackPath": "/signin-oidc"
  },
  "AzureOpenAI": {
    "Endpoint": "https://<your-resource>.openai.azure.com/",
    "DeploymentName": "<your-deployment>",
    "ApiKey": "<use-key-vault-or-env-var>"
  },
  "Cors": {
    "AllowedOrigins": []
  }
}
```
> **Note:** Outside `Development`, the application fails fast at startup if `AzureAd` configuration is missing.

---

## Documentation & Refactor Records
- [Architecture Overview](docs/ARCHITECTURE.md)
- [Comprehensive Audit Report](docs/AUDIT-REPORT.md)
- [Engineering & UX Learning Guide](docs/LEARNING-GUIDE.md)
- [Decisions, Architecture Log & Track Timings](docs/DECISIONS-AND-LOG.md)
- [Session Prompts Record](docs/PROMPTS-RECORD.md)
- [Roadmap Status](docs/ROADMAP_STATUS.md)

## Release History (P0–P3 Refactor)
- **`v2.0.0-p0-security`** — Security & stability hardening (0 warnings, 0 CVEs, global auth, XSS elimination, per-user isolation)
- **`v2.1.0-p1-ux-refactor`** — Responsive UX/UI redesign guided by 6 UX psychology principles (live-verified)
- **`v2.2.0-p2-architecture`** — Clean Architecture repository interfaces, real Semantic Kernel completion, aggregated dashboard API
- **`v2.3.0-p3-quality`** — Full xUnit + `WebApplicationFactory` test suite, complete documentation, and Learning Guide
