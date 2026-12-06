# Track Charter: `track/v5-cloud-prod-deploy` (V5 — Live Cloud Connectors & Production Deployment)

**Branched From:** `main` (`v2.5.0-ci-migrations-hygiene`)  
**Isolation Rule:** Dedicated production-hardening & live Azure integration branch — completely isolated from local/demo builds on `main`.

## Planned Scope
1. **Live Azure Resource Manager (ARM) Connector**:
   - Integrate `Azure.ResourceManager.Compute` + `DefaultAzureCredential` (Managed Identity) into `AzureVmPlugin` with RBAC + explicit approval gates for `Stop`/`Restart`.
2. **Production Identity, Secrets & Database**:
   - Wire production **Microsoft Entra ID** (`TenantId`, `ClientId`), **Azure OpenAI**, **Azure Key Vault**, and **Azure SQL / PostgreSQL** EF Core provider (`Persistence:Provider = SqlServer | Postgres`).
3. **Containerization & Infrastructure as Code**:
   - Multi-stage non-root `Dockerfile` + `.dockerignore` (verifying Linux `index.html` & health probe).
   - Azure Container Apps / App Service Bicep template + GitHub Actions deployment workflow.
4. **Verification & Release**:
   - Staging smoke tests, security header/TLS verification, 0 CVEs, and tag `v5.0.0-cloud-prod` when ready.
