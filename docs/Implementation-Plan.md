# Enterprise Project Structure & Implementation Plan — GCS Automation Tool

> **Document Status:** Phase 0 Deliverable (Ready for Review before Phase 1 Execution)  
> **Technology Stack:** Angular 21 (TypeScript) | .NET 10 LTS ASP.NET Core Web API (C#) | EF Core 9 / 10 + SQL Server | Playwright for .NET | SignalR | Swagger/OpenAPI

---

## 1. Complete Enterprise Solution Structure

```text
GCS-Automation-Tool/
│
├── frontend/
│   └── gcs-automation-ui/                       # Angular 21 Workspace (strict TypeScript, standalone/feature modules)
│       ├── angular.json
│       ├── package.json
│       ├── tsconfig.json
│       └── src/
│           └── app/
│               ├── core/                        # Auth guards, HTTP interceptors, SignalR client, error handling, config
│               ├── shared/                      # Reusable UI components, status badges, approval dialogs, pipes
│               ├── dashboard/                   # Active jobs overview, pending approvals queue, environment locks
│               ├── update-jobs/                 # Job creation wizard, attachment upload, job lifecycle state view
│               ├── ticket-analysis/             # Extracted field review UI, source evidence viewer, conflict resolution
│               ├── tracker-management/          # Dynamic worksheet/column preview, mapping review, completed export
│               ├── region-management/           # Studio vs Ticket region comparison, category classification view
│               ├── studio-connection/           # URL validation status, volatile credential entry, manual MFA prompt
│               ├── pre-check/                   # Version, ChemAdvisor, Subformat, Rule Group pre-check dashboard
│               ├── template-backup/             # Power Designer backup execution & verification view
│               ├── subformat-resync/            # Region-by-region Supplement/Reference/Labels/Reserved Data flow
│               ├── rule-group-resync/           # Region-by-region Rule Group & wizard resync + PCN deferral view
│               ├── japan-workflow/              # Isolated Japan status, instruction entry, safety & SQL gate UI
│               ├── approvals/                   # Centralized approval history & live interactive approval inbox
│               ├── evidence/                    # Masked screenshot gallery & state transition evidence viewer
│               ├── reports/                     # Job summary, region, Subformat, Rule Group, blocked & audit exports
│               └── administration/              # Central business-rule config, URL allowlists, quarters, mappings
│
├── backend/
│   ├── GcsAutomation.Domain/                    # Pure enterprise entities, enums, state machine rules, domain exceptions
│   │   ├── Common/                              # BaseEntity, AuditableEntity, Result patterns
│   │   ├── Customers/                           # Customer, CustomerEnvironment, CustomerClassification
│   │   ├── UpdateJobs/                          # UpdateJob, JobStatus, ExecutionAttempt
│   │   ├── Tickets/                             # TicketDocument, ExtractedTicketField, FieldConflict
│   │   ├── Trackers/                            # TrackerDocument, TrackerWorksheetMapping, TrackerUpdate
│   │   ├── Regions/                             # RegionInstructionDocument, RegionDiscovery, RegionCategory
│   │   ├── StudioSessions/                      # StudioSessionMetadata (NO secrets/cookies), EnvironmentLock
│   │   ├── PreChecks/                           # PreCheckResult, StudioVersionCheck, ChemAdvisorCheck
│   │   ├── Backups/                             # BackupRecord
│   │   ├── SubformatResync/                     # SubformatRecord, SubformatItemType
│   │   ├── RuleGroupResync/                     # RuleGroupRecord, RuleGroupCategory
│   │   ├── JapanWorkflow/                       # JapanTaskRecord, JapanApprovalGate
│   │   ├── Approvals/                           # WorkflowApproval, ForceResyncApproval, ApprovalType
│   │   ├── Evidence/                            # EvidenceFile
│   │   ├── Audit/                               # AuditEvent (append-only)
│   │   └── Reports/                             # Report definitions & projections
│   │
│   ├── GcsAutomation.Application/               # Use cases, CQRS/service interfaces, DTOs, validators, state orchestration
│   │   ├── Common/                              # Interfaces (IAppDbContext, ICredentialVault, IAuditService, ISignalRNotifier)
│   │   ├── Customers/
│   │   ├── UpdateJobs/
│   │   ├── Tickets/                             # ITicketParser, ITicketExtractionService
│   │   ├── Trackers/                            # ITrackerInspector, ITrackerWriter
│   │   ├── Regions/                             # IRegionComparisonService
│   │   ├── StudioSessions/                      # IStudioUrlValidator, IMfaCoordinator
│   │   ├── PreChecks/
│   │   ├── Backups/
│   │   ├── SubformatResync/
│   │   ├── RuleGroupResync/
│   │   ├── JapanWorkflow/
│   │   ├── Approvals/                           # Reusable Human Approval Engine & checkpoint orchestration
│   │   ├── Evidence/
│   │   ├── Audit/
│   │   └── Reports/
│   │
│   ├── GcsAutomation.Infrastructure/            # EF Core 9 DbContext, migrations, file storage, Excel/Doc parsers, security
│   │   ├── Persistence/                         # GcsDbContext, Entity Configurations, Interceptors, Repositories
│   │   ├── Security/                            # In-memory DPAPI/protected credential store, SSRF validator, secret redactor, malware scan adapter
│   │   ├── DocumentParsing/                     # PDF, DOCX, XLSX, OCR/Image parsers + safe upload validation
│   │   ├── Excel/                               # ClosedXML/OpenXML dynamic inspector & formula-preserving writer
│   │   ├── Storage/                             # Immutable upload store & evidence file store
│   │   ├── Configuration/                       # WorkflowConfiguration provider (DB + appsettings)
│   │   ├── Customers/ ... /Reports/             # Domain-aligned infrastructure implementations
│   │
│   ├── GcsAutomation.WebApi/                    # ASP.NET Core 9 REST API, SignalR Hubs, Swagger, Auth middleware
│   │   ├── Controllers/                         # Thin feature controllers per domain area
│   │   ├── Hubs/                                # JobWorkflowHub (SignalR - secret-free payloads)
│   │   ├── Middleware/                          # Exception handling, audit correlation, security headers
│   │   ├── Configuration/                       # DI registration & appsettings.Template.json
│   │   └── Program.cs
│   │
│   └── GcsAutomation.AutomationWorker/          # Dedicated .NET 9 Background Worker + Playwright for .NET
│       ├── Workers/                             # Job execution & queue listener (1 active job per environment)
│       ├── PageObjects/                         # Verified Playwright POMs (Login, StudioHome, AboutVersion, RegLoader, PowerDesigner, SubformatFromGcs, RuleGroupFromGcs, ImportWorkflow)
│       ├── Orchestration/                       # Idempotent step executors, disconnect reconciler, screenshot masker
│       └── Services/                            # Isolated BrowserContext factory & volatile credential consumer
│
├── tests/
│   ├── GcsAutomation.UnitTests/                 # Domain state machine, ticket/tracker logic, approval rules, redaction
│   ├── GcsAutomation.IntegrationTests/          # WebApi + EF Core SQL Server/Testcontainers, upload & workflow tests
│   ├── GcsAutomation.ArchitectureTests/         # NetArchTest enforcing Clean Architecture & zero domain dependencies
│   └── GcsAutomation.AutomationTests/           # Playwright tests against MockStudio / approved non-prod Studio
│
├── database/
│   ├── migrations/                              # Generated SQL migration scripts for DBA review
│   ├── schema/                                  # Normalized SQL reference & constraints documentation
│   └── seed/                                    # Configurable lookup templates (NO fake customer/golden data)
│
├── docs/
│   ├── Business-Workflow-Analysis.md
│   ├── Requirements-Specification.md
│   ├── Architecture.md
│   ├── Business-Rules.md
│   ├── Tracker-Data-Dictionary.md
│   ├── Studio-Navigation-Mapping.md
│   ├── Security-Requirements.md
│   ├── API-Documentation.md
│   ├── Implementation-Plan.md
│   ├── Implementation-Status.md
│   ├── Open-Questions.md
│   └── Test-Plan.md
│
├── scripts/
│   └── Initialize-GcsAutomationTool.ps1         # Single idempotent project creation script
│
└── GCS-Automation-Tool.sln
```

---

## 2. Normalized Database Entities (25 Required Core Tables)

All persisted in Microsoft SQL Server via EF Core 9 with foreign keys, unique indexes, optimistic concurrency (`RowVersion`), workflow state constraints, and zero persisted Studio credentials/OTPs/cookies:

1. `Users` | 2. `Roles` | 3. `Customers` | 4. `CustomerEnvironments` | 5. `UpdateJobs` | 6. `TicketDocuments` | 7. `TrackerDocuments` | 8. `RegionInstructionDocuments` | 9. `ExtractedTicketFields` | 10. `StudioSessions` (metadata only) | 11. `StudioVersionChecks` | 12. `ChemAdvisorChecks` | 13. `RegionDiscoveries` | 14. `PreCheckResults` | 15. `BackupRecords` | 16. `SubformatRecords` | 17. `RuleGroupRecords` | 18. `WorkflowSteps` | 19. `WorkflowApprovals` | 20. `ForceResyncApprovals` | 21. `ExecutionAttempts` | 22. `EvidenceFiles` | 23. `TrackerUpdates` | 24. `AuditEvents` (append-only) | 25. `WorkflowConfigurations`.

---

## 3. Phased Implementation Plan (Phases 0–10)

| Phase | Name | Key Deliverables | Exit / Approval Gate |
|---|---|---|---|
| **Phase 0** | **Business Document Analysis** | Inspect SOP, ticket, tracker, region Excel; produce 6 analysis docs + architecture plan + `Initialize-GcsAutomationTool.ps1`. | All input docs inspected (or gaps logged in `Open-Questions.md`); user approves proceeding to Phase 1. |
| **Phase 1** | **Project Foundation** | Run `Initialize-GcsAutomationTool.ps1`; implement EF Core 9 entities & migrations; auth/RBAC skeleton; structured logging with redaction; Swagger; SignalR hub; Architecture & Unit tests. | Solution builds cleanly (`dotnet build`, `ng build`), migrations generate cleanly, baseline tests pass. |
| **Phase 2** | **Document Management** | Immutable upload pipeline, malware scan hook, multi-format ticket parsers (PDF/DOCX/XLSX/Image), dynamic Excel tracker & region inspector, conflict review UI, Customer Classification Gate. | Tested extraction, classification routing (`eLite`/`Managed Services`/`Unknown`), and original file preservation. |
| **Phase 3** | **Customer Studio Connection** | SSRF/allowlist URL validator, volatile protected-memory credential store, Playwright Worker isolated contexts, login automation, manual MFA pause/resume via SignalR. | Verified MFA pause/resume & zero credential leakage in DB/logs/SignalR. |
| **Phase 4** | **Automated Pre-Check** | `About → Version`, `RegLoader/Browser`, `Subformat` & `Rule Group` discovery, Studio-vs-Ticket region count reconciliation, Japan/Transportation/PCN detection, Pre-Check approval UI. | Mismatch pause, category separation, and `NOT_VERIFIED` handling verified by tests. |
| **Phase 5** | **Old Authoring Template Backup** | `Power Designer` page object, configurable SOP backup code & `Old_GHS_YR/MON/DATE` naming, Studio save verification, evidence & progressive tracker update. | Backup creation, verification, and non-verified blocking tested. |
| **Phase 6** | **Subformat from GCS Resync** | Non-Japan loop, `Supplement → Reference → Labels → Reserved Data`, `No Change` / Force Resync approval, verified import sequence, per-item & per-region checkpoints, PCN deferral. | All Subformat scenarios (missing Supplement/Labels, Force Resync approve/decline, PCN deferral) verified. |
| **Phase 7** | **Rule Group from GCS Resync** | Non-Japan region-by-region Rule Group loop, category separation, Force Resync approval, verified import sequence, SOP-vs-ticket conflict pause for PCN. | Region-by-region approval & PCN conflict pause verified. |
| **Phase 8** | **Japan Special Workflow** | Isolated Japan task board, explicit instruction requirement, `NOT_PROCESSED` default state, destructive SQL multi-gate safeguard. | Verified Japan never enters standard loops and cannot auto-execute. |
| **Phase 9** | **Reporting & Audit** | Progressive formula-preserving tracker export, masked evidence index, append-only audit export, 8 required summary/completion/failure reports. | Full tracker preservation & all 25 test scenarios green. |
| **Phase 10** | **Enterprise Testing & Deployment** | Full 25+ test suite against MockStudio / approved non-prod Studio, security & disconnect recovery tests, IIS + Windows Service deployment guide, UAT & backup/restore validation. | UAT sign-off & .NET 9 runtime risk sign-off for production deployment. |
