# Test Plan — GCS Automation Tool

## Test Pyramid

1. **Architecture Tests (`GcsAutomation.ArchitectureTests`):** Clean Architecture layer dependency enforcement (`NetArchTest` / reflection) and zero secret property prohibitions across Domain entities.
2. **Unit Tests (`GcsAutomation.UnitTests`):** Domain state machine transitions, Customer Classification gate (`eLite` / `Managed Services` / `Unknown`), Japan isolation & 4-gate destructive safeguards, approval engine (never auto-approves).
3. **Integration Tests (`GcsAutomation.IntegrationTests`):**
   - Foundation (`FoundationIntegrationTests`): All 26 normalized SQL Server tables, zero secret columns, DI lifetime safety, append-only `AuditEvents`, `RegexSecretRedactor`, `InMemoryVolatileCredentialStore`.
   - Phase 2–9 Workflow Tests (`Phase2DocumentTests` .. `Phase9ReportingTests`): Document security, ClosedXML dynamic inspection & formula-preserving writes, ticket conflict detection, SSRF URL validator, Pre-Check statuses & category separation, Power Designer backup gates, Subformat order & Force Resync & PCN deferral, Rule Group single-region loop & PCN conflict pause, Japan workflow, and 8 operational reports + finalized tracker export.
   - Phase 10 Enterprise Security & Recovery (`Phase10EnterpriseTests`): Production malware fail-closed check, fail-closed auth without dev headers, `/api/health` & `/api/health/ready` secret-free readiness, multi-phase workbook preservation chain, and disconnect recovery + idempotent replay blocking.
4. **Browser Automation Tests (`GcsAutomation.AutomationTests`):** Playwright `.NET` headless tests executed against isolated local `MockStudio` HTTP listeners (never against production Studios): studio login + manual MFA pause/resume in same context, unexpected page screenshot capture, Pre-Check DOM reading, Power Designer backup, Subformat/Rule Group `Force Resync` + `Complete -> No Change` verification, Japan exclusion, and full unified end-to-end MockStudio chain + `EnvironmentLockCoordinator` concurrency test (`PlaywrightEndToEndTests`).
5. **Frontend Tests (`frontend/gcs-automation-ui`):** Angular 21 + Vitest component specs covering routing/shell, Tracker preview, Pre-Check, Studio Connection, Template Backup, Subformat Resync, Rule Group Resync, Japan Workflow, and Reporting/Final Completion.

---

## Scenario Traceability

Full mapping across all 25 mandatory enterprise verification scenarios is maintained in [UAT-Readiness-Checklist.md](file:///d:/Projects/GCS_Automation_Tool/docs/UAT-Readiness-Checklist.md).
