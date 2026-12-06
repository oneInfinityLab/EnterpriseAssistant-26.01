# Track Charter: `track/v4-sk-tools-teams` (V4 — Semantic Kernel Tool Calling & Microsoft Teams Bot)

**Branched From:** `main` (`v2.5.0-ci-migrations-hygiene`)  
**Isolation Rule:** All V4 development happens exclusively on this branch so `main` and `track/v3-ariba-rag` remain unaffected.

## Planned Scope
1. **Semantic Kernel Automatic Function Calling (`[KernelFunction]`)**:
   - Annotate `IssuePlugin`, `PocPlugin`, `WeekendExclusionPlugin`, `AzureVmPlugin`, and `KnowledgeSearchPlugin` with `[KernelFunction]` and `[Description]`.
   - Register plugins into `Kernel` with `FunctionChoiceBehavior.Auto()` so Azure OpenAI dynamically invokes tools with structured arguments and approval confirmation for mutating actions.
2. **Microsoft Teams Bot Adapter**:
   - Add Bot Framework / Teams activity handler sharing the exact same `IAssistantOrchestrator` and Entra ID identity pipeline.
   - Adaptive Card templates for Issue, POC, Weekend Exclusion, and Azure VM confirmations.
3. **Verification & Release**:
   - Full unit + integration tests, 0 warnings, 0 CVEs, CI green, and tag `v4.0.0-v4-sk-tools-teams` when ready.
