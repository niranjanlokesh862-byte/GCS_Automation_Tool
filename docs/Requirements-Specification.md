# Requirements Specification — GCS Automation Tool

> **Document Status:** Phase 0 Baseline  
> **Scope:** Initial Release up to Rule Group from GCS Resync (with extensible architecture for post-Rule Group phases).

---

## 1. Mandatory Technology Stack

| Layer | Specification | Notes |
|---|---|---|
| Frontend | Angular 21 (TypeScript) | Feature-modular SPA |
| Backend | .NET 9 / ASP.NET Core Web API (C#) | Clean layered architecture + Worker Service |
| Database | Microsoft SQL Server + EF Core 9 | Normalized schema, migrations, optimistic concurrency |
| Browser Automation | Playwright for .NET | Isolated per-job contexts, Page Object Model |
| API Documentation | Swagger / OpenAPI | Enabled for backend contracts |
| Real-Time Updates | SignalR | Live job progress & approval prompts (no secrets) |
| Authentication | Company-approved identity/auth | RBAC enforced across API & UI |
| Hosting | Internal Windows Server / IIS | Subject to company deployment standards |

> **Runtime Lifecycle Risk Disclosure (.NET 9):**  
> .NET 9 (STS) has reached end of support. Before production deployment, formal security risk acknowledgment and company architecture approval are required (or an approved migration path to an LTS runtime must be authorized).

---

## 2. Functional Requirements by Module

### Module 1 — Customer Update Job
- **FR-1.1:** Create a uniquely identified Update Job with customer name/identifier, environment (`PROD` / non-`PROD`), customer type, ticket number, requested quarter, Studio URL, expected region count, employee owner, job status, and timestamps.
- **FR-1.2:** Support uploading multiple ticket attachments (`PDF`, `DOCX`, `XLSX`, images/screenshots), one Excel tracker template (`.xlsx`), and one Excel region instruction file (`.xlsx`).
- **FR-1.3:** Preserve original uploaded files immutably (hash + read-only archival) and never mutate originals.
- **FR-1.4:** Accept Studio credentials (username/password) securely in protected volatile memory for the active job only.

### Module 2 — Customer Ticket Analysis
- **FR-2.1:** Parse supported ticket formats and extract: customer name, customer type, environment, Studio URL, site version/patch, ChemAdvisor version/quarter, Transport DB version/quarter, current/requested content versions, region count, Japan/Transportation/PCN requirements, customizations, additional instructions, and special synchronization order.
- **FR-2.2:** Surface extracted values with source document evidence in a review UI; require employee confirmation/correction before advancing.
- **FR-2.3:** Flag conflicting or unreadable fields as requiring review; block progression until mandatory conflicts are resolved.
- **FR-2.4:** Enforce Customer Classification Gate (`eLite` proceeds after verification; `Managed Services` pauses & routes to PM Team; `Unknown`/other pauses for authorized confirmation).

### Module 3 — Excel Tracker Analysis
- **FR-3.1:** Dynamically inspect uploaded `.xlsx` workbooks without hardcoding sheet names or column letters.
- **FR-3.2:** Preserve original worksheet names, headers, formulas, formatting, dropdowns/data validation, and hidden worksheets.
- **FR-3.3:** Update tracker cells progressively on a working copy as verified milestones complete (up to Rule Group resync for initial scope).

### Module 4 — Region Discovery (Studio Source of Truth)
- **FR-4.1:** Discover actual geographical regions and special configuration entries directly from Customer Studio (`Subformat from GCS` and `Rule Group from GCS`).
- **FR-4.2:** Separate geographical regions from special categories (`Global`, `Transportation`, `PCN`) using centrally configurable classification mappings.
- **FR-4.3:** Compare discovered geographical region count against ticket expected count; pause on mismatch for employee investigation/approval.

### Module 5 — Customer Studio Connection
- **FR-5.1:** Validate Studio URL against company-approved allowlists (supporting approved internal/private addresses while preventing SSRF/DNS rebinding).
- **FR-5.2:** Launch isolated Playwright context, submit employee-supplied credentials, detect MFA, pause for manual MFA completion, and confirm Studio access.
- **FR-5.3:** Never persist passwords, OTPs, cookies, or tokens to SQL Server, tracker files, logs, screenshots, or SignalR payloads.

### Module 6 — Automated Pre-Check
- **FR-6.1:** Verify Studio version (`? → About → Version`), ChemAdvisor quarter (`Authoring → RegLoader/Browser`), Subformat state, and Rule Group state.
- **FR-6.2:** Report checks using standardized statuses: `MATCH`, `MISMATCH`, `NOT_VERIFIED`, `PENDING_REVIEW`, `NOT_APPLICABLE`, `BLOCKED`.
- **FR-6.3:** Never infer absence from inaccessible/missing records; require employee approval of Pre-Check before backup/resync.

### Module 7 — Old Authoring Template Backup
- **FR-7.1:** For each applicable region in `Authoring → Power Designer`, create a backup subformat using centrally configured SOP backup code and `Old_GHS_YR/MON/DATE` description, copy from `GHS (Authoring)`, select `Create All`, save, verify creation in Studio, capture evidence, and update tracker.

### Module 8 — Subformat from GCS Resync
- **FR-8.1:** Process non-Japan regions one at a time in order: `Supplement` → `Reference` → `Labels` (if present) → `Reserved Data`.
- **FR-8.2:** Pause on `No Change` and require explicit employee approval for Force Resync.
- **FR-8.3:** Execute verified import sequence (`Check All Rebuild` → `OK` → `Check All Use Existing` → `Complete` → verify `Complete` → `Next` → `Back to Import Content` → verify `No Change`).
- **FR-8.4:** Pause for employee confirmation after every item (or absence notification) and after every region.
- **FR-8.5:** Defer PCN Subformat until after Rule Group resync completes.

### Module 9 — Japan Controlled Workflow
- **FR-9.1:** Exclude Japan from standard Subformat and Rule Group loops.
- **FR-9.2:** Record `NOT_PROCESSED — EXPLICIT JAPAN INSTRUCTION REQUIRED` unless explicit authorized Japan instructions are provided.
- **FR-9.3:** Block any destructive Japan SQL/cleanup operation unless approved Japan SOP, verified backup, explicit authorized approval, and policy permissions are confirmed.

### Module 10 — Rule Group from GCS Resync
- **FR-10.1:** Process non-Japan regions one at a time in `Rule Group from GCS` with `No Change` / Force Resync approval gates, verified import sequence, evidence capture, and inter-region employee approval.
- **FR-10.2:** Classify Regional Rule Groups, Transportation wizards, Global wizards, and PCN-related Rule Groups via configurable mappings.
- **FR-10.3:** Pause for authorized review if ticket-specific PCN order conflicts with company SOP.

### Module 11 — Human Approval & Notification Engine
- **FR-11.1:** Support all 10 independent approval checkpoints with full audit metadata (Job ID, step, type, requester, decision maker, timestamp, decision, remarks, Studio record, evidence reference).
- **FR-11.2:** Never auto-approve on timeout; pause indefinitely until an authorized employee responds.

### Module 12 — Evidence, Tracker & Audit
- **FR-12.1:** Capture masked screenshots and state transition records for every operation; maintain an append-only `AuditEvents` log.
- **FR-12.2:** Generate completed tracker workbook, job summary, region-wise completion report, Subformat report, Rule Group report, pending/blocked items report, evidence index, and audit history.

---

## 3. Non-Functional & Security Requirements (Summary)

- **Durability & Idempotency:** Persistent state machine supporting pause, resume, cancellation, and safe reconciliation after browser disconnect (never blindly retry a mutation).
- **Concurrency Safety:** Maximum one active job per Studio environment unless explicitly approved.
- **Upload Security:** Extension + magic-byte content validation, safe document parsing, and company-approved malware scanning before parsing.
- **Zero Hardcoding:** All quarters, selectors, backup codes, region classifications, approval policies, and URL allowlists stored in centralized configuration/database tables.
