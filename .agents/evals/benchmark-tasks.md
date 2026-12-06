# Private Repo Eval Suite

Run new models or agent configurations against these historical tasks and score **Pass Rate** and **Token Cost**:

1. **[Security / Bugfix] Enforce global auth, eliminate DOM XSS, and isolate per-user sessions** — Base commit: `d81a819` | Verify: `dotnet test EnterpriseAssistant.sln --configuration Release --nologo`
2. **[Feature] Add EF Core SQLite persistence and Azure VM workflow** — Base commit: `91f143a` | Verify: `dotnet test EnterpriseAssistant.sln --configuration Release --nologo`
