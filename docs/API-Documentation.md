# API Documentation — GCS Automation Tool

Swagger / OpenAPI is enabled in Development at `/swagger` (`GcsAutomation.WebApi`).

## Phase 1 & Phase 2 Endpoints

| Method | Route | Auth | Purpose |
|---|---|---|---|
| `GET` | `/api/health` | Anonymous | Service & runtime health status |
| `GET` | `/api/updatejobs?take=50` | Authorized | List recent customer update jobs |
| `GET` | `/api/updatejobs/{id}` | Authorized | Get update job summary by ID |
| `POST` | `/api/updatejobs` | Authorized | Create a new update job (with 1-active-job-per-environment guard) |
| `GET` | `/api/jobs/{jobId}/documents` | Authorized | List uploaded documents & discovered Excel tracker schema |
| `POST` | `/api/jobs/{jobId}/documents/tickets` | Authorized | Upload multiple ticket attachments (`.pdf`, `.docx`, `.xlsx`, images, `.txt`) |
| `POST` | `/api/jobs/{jobId}/documents/tracker` | Authorized | Upload Excel tracker (`.xlsx`), preserve immutable original, create working copy, discover sheets/formulas/validations |
| `POST` | `/api/jobs/{jobId}/documents/region-instructions` | Authorized | Upload Region Instruction `.xlsx` (supporting reference only) |
| `GET` | `/api/jobs/{jobId}/tracker/preview?worksheet=&maxRows=100` | Authorized | Preview any discovered worksheet (including hidden sheets) and formula cells |
| `GET` | `/api/jobs/{jobId}/tracker/download-original` | Authorized | Download original immutable uploaded tracker `.xlsx` |
| `GET` | `/api/jobs/{jobId}/tracker/download-working` | Authorized | Download working copy `.xlsx` |
| `POST` | `/api/jobs/{jobId}/tickets/analyze` | Authorized | Parse uploaded ticket files & detect conflicts / manual review items |
| `GET` | `/api/jobs/{jobId}/tickets/fields` | Authorized | Get extracted ticket fields and evidence |
| `POST` | `/api/jobs/{jobId}/tickets/confirm` | Authorized | Confirm extracted fields, enforce conflict gate, and apply Customer Classification routing |
| `GET` | `/api/jobs/{jobId}/studio-connection/status` | Authorized | Get latest Studio session metadata (no passwords/OTPs/cookies) |
| `POST` | `/api/jobs/{jobId}/studio-connection/validate-url` | Authorized | Validate target Studio URL against allowlist & SSRF checks |
| `POST` | `/api/jobs/{jobId}/studio-connection/connect` | Authorized | Initialize Studio session with short-lived volatile credentials |
| `POST` | `/api/jobs/{jobId}/studio-connection/mark-mfa` | Authorized | Pause workflow (`PausedForMfa`) for manual MFA completion |
| `POST` | `/api/jobs/{jobId}/studio-connection/confirm-mfa` | Authorized | Resume workflow after employee confirms manual MFA completion |
| `POST` | `/api/jobs/{jobId}/studio-connection/disconnect` | Authorized | Close Studio session and purge volatile credentials |
| `GET` | `/api/jobs/{jobId}/pre-check/summary` | Authorized | Get Studio version, ChemAdvisor quarter, region discovery, and Pre-Check results |
| `POST` | `/api/jobs/{jobId}/pre-check/evaluate` | Authorized | Record and evaluate Studio Pre-Check observations & region counts |
| `POST` | `/api/jobs/{jobId}/pre-check/regions/confirm` | Authorized | Confirm or reclassify Studio-discovered regions and reconcile mismatch |
| `POST` | `/api/jobs/{jobId}/pre-check/approve` | Authorized | Approve, pause, or decline Pre-Check completion before Template Backup |
| `GET` | `/api/jobs/{jobId}/backups` | Authorized | Get backup SOP policy, applicable regions, and Studio-verified backups |
| `POST` | `/api/jobs/{jobId}/backups/record` | Authorized | Record a region backup outcome, evidence, and progressive tracker update |
| `POST` | `/api/jobs/{jobId}/backups/confirm` | Authorized | Confirm verified backups before advancing to Subformat resync |
| `GET` | `/api/jobs/{jobId}/subformat-resync` | Authorized | Get standard non-Japan Subformat records & deferred PCN items |
| `POST` | `/api/jobs/{jobId}/subformat-resync/initialize` | Authorized | Initialize ordered Subformat queue (excluding Japan, deferring PCN) |
| `POST` | `/api/jobs/{jobId}/subformat-resync/inspect-item` | Authorized | Record Studio item presence/Action and trigger Force Resync or absent prompt |
| `POST` | `/api/jobs/{jobId}/subformat-resync/force-resync/decide` | Authorized | Approve, decline, or pause Force Resync |
| `POST` | `/api/jobs/{jobId}/subformat-resync/complete-item` | Authorized | Verify `Complete` + `No Change` outcome and record idempotency/evidence |
| `POST` | `/api/jobs/{jobId}/subformat-resync/continue` | Authorized | Confirm item/region continuation checkpoint |
| `GET` | `/api/jobs/{jobId}/rule-group-resync` | Authorized | Get non-Japan Rule Group records, PCN conflict check, and readiness status |
| `POST` | `/api/jobs/{jobId}/rule-group-resync/initialize` | Authorized | Initialize non-Japan Rule Group queue & detect SOP-vs-ticket PCN conflicts |
| `POST` | `/api/jobs/{jobId}/rule-group-resync/inspect` | Authorized | Inspect active region/category Rule Group Action (enforcing 1-region pacing) |
| `POST` | `/api/jobs/{jobId}/rule-group-resync/force-resync/decide` | Authorized | Approve, decline, or pause Rule Group Force Resync |
| `POST` | `/api/jobs/{jobId}/rule-group-resync/complete-item` | Authorized | Verify `Complete` + `No Change` outcome and record idempotency/evidence |
| `POST` | `/api/jobs/{jobId}/rule-group-resync/continue-region` | Authorized | Approve or halt advancing to next Rule Group region/category |
| `GET` | `/api/jobs/{jobId}/japan` | Authorized | Get isolated Japan status (`NOT_PROCESSED` default) and SOP gate check |
| `POST` | `/api/jobs/{jobId}/japan/submit-instruction` | Authorized | Submit explicit Japan instructions (enforces 4-gate check for destructive steps) |
| `POST` | `/api/jobs/{jobId}/japan/decide` | Authorized | Authorize, decline, or record `NOT_PROCESSED` for Japan |
| `GET` | `/api/jobs/{jobId}/reports/package` | Authorized | Get full 7-part report package (Job Summary, Region, Subformat, Rule Group, Pending/Blocked, Evidence, Audit) |
| `POST` | `/api/jobs/{jobId}/reports/finalize-tracker` | Authorized | Generate completed Excel tracker copy without altering original |
| `POST` | `/api/jobs/{jobId}/reports/final-approve` | Authorized | Record Final Job Completion approval & finalize tracker |
| `GET` | `/api/jobs/{jobId}/reports/audit-export` | Authorized | Download append-only Audit History as CSV |
| `GET` | `/api/jobs/{jobId}/evidence` | Authorized | List masked Studio evidence index for a job |
| `GET` | `/api/jobs/{jobId}/evidence/{evidenceId}/file` | Authorized | Stream masked evidence artifact file |
| `GET` | `/api/approvals/pending?updateJobId=` | Authorized | List pending human approval checkpoints |
| `GET` | `/api/approvals/history?updateJobId=` | Authorized | List full approval decision audit history |
| `POST` | `/api/approvals/{approvalId}/decide` | Authorized | Record explicit employee approval/decline/pause decision |
| `GET` | `/api/configurations?category=` | Authorized | List active centralized workflow configurations |
| `PUT` | `/api/configurations` | `Administrator` | Upsert centralized business-rule configuration |

## SignalR Hub

- **Endpoint:** `/hubs/workflow` (`JobWorkflowHub`, `[Authorize]`)
- **Client Groups:** `JoinJobGroup(jobId)`, `LeaveJobGroup(jobId)`
- **Server Events:** `JobUpdated`, `DashboardUpdated` (`WorkflowNotificationDto`, secret-redacted)
