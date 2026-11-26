# Architecture — GCS Automation Tool

## 1. Layered Clean Architecture

- **Frontend (`frontend/gcs-automation-ui`):** Angular 21 standalone components organized into 17 feature folders (`core`, `shared`, `dashboard`, `update-jobs`, `ticket-analysis`, `tracker-management`, `region-management`, `studio-connection`, `pre-check`, `template-backup`, `subformat-resync`, `rule-group-resync`, `japan-workflow`, `approvals`, `evidence`, `reports`, `administration`).
- **Domain (`GcsAutomation.Domain`):** Zero dependencies on infrastructure, EF Core, ASP.NET Core, or Playwright. Holds all 25 normalized domain entities, `JobStateMachine`, and `JapanIsolationPolicy`.
- **Application (`GcsAutomation.Application`):** Use cases (`UpdateJobService`, `ApprovalService`, `CustomerClassificationPolicy`) and pure repository/security abstractions.
- **Infrastructure (`GcsAutomation.Infrastructure`):** EF Core 9 `GcsDbContext` targeting SQL Server, normalized entity configurations with optimistic concurrency (`RowVersion`) and SQL Server cascade-safe foreign keys, `RegexSecretRedactor`, `InMemoryVolatileCredentialStore`, `CompanyAuthenticationHandler`, and append-only `AuditService`.
- **WebApi (`GcsAutomation.WebApi`):** REST controllers, SignalR `JobWorkflowHub`, Swagger/OpenAPI, security headers & global exception redaction middleware.
- **AutomationWorker (`GcsAutomation.AutomationWorker`):** Dedicated background worker host with `EnvironmentLockCoordinator` (enforcing single-active-job-per-environment safety) and isolated Playwright contexts (added in Phase 3+).
