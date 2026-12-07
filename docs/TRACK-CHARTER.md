# Consolidated Release Track — `develop` (V3 + V4 + V5)

This branch integrates the three isolated release tracks:
1. **V3 (`track/v3-ariba-rag`):** Approval-gated SAP Ariba Procurement workflow, EF Core migration (`AddAribaRequisitions`), UI promotion, and TF-IDF RAG knowledge search (`RagKnowledgeProvider`).
2. **V4 (`track/v4-sk-tools-teams`):** Semantic Kernel `[KernelFunction]` auto tool calling (`UserScopedEnterpriseTools`), `/api/plugins/tools`, and Microsoft Teams Bot Adaptive Card v1.5 adapter (`TeamsBotController`, `AdaptiveCardBuilder`).
3. **V5 (`track/v5-cloud-prod-deploy`):** Multi-stage non-root `Dockerfile`, Azure Container Apps Bicep IaC (`infra/main.bicep`), configurable EF Core provider switch (`Sqlite`/`SqlServer`/`Npgsql`), HTTPS Azure Key Vault hook, approval-gated `ArmAzureVmExecutor`, and `deploy-azure.yml`.
