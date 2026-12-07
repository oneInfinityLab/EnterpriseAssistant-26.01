# Track Charter: `track/v3-ariba-rag` (V3 — Ariba Procurement & RAG Knowledge Search)

**Branched From:** `main` (`v2.5.0-ci-migrations-hygiene`)  
**Isolation Rule:** All V3 development happens exclusively on this branch so `main` stays a clean, releasable V2 baseline.

## Planned Scope
1. **Ariba Procurement Plugin (`AribaPlugin`)**:
   - Models (`AribaRequisitionRequest`, `AribaRequisitionResponse`) with DataAnnotations & approval-gated workflow state (`PendingApproval → Approved → Ordered`).
   - Repository (`IAribaRepository` + `EfAribaRepository` + EF Core migration).
   - API endpoint (`POST /api/workflow/ariba`) + conversational commands (`"create ariba ..."`, `"my ariba"`).
   - UI promotion from *Upcoming Integrations (V3)* into active pinnable **Workflows** with Smart Defaults & KPI integration.
2. **RAG Knowledge Search**:
   - Replace `MockKnowledgeProvider` with an interface-backed RAG provider (Azure AI Search / SharePoint / local vector embeddings fallback) with cited document snippets in chat.
3. **Verification & Release**:
   - Full xUnit + SQLite integration tests, 0 warnings, 0 CVEs, CI green, and tag `v3.0.0-v3-ariba-rag` when ready to merge.
