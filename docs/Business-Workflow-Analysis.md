# Business Workflow Analysis — GCS Automation Tool

> **Document Status:** Phase 0 Baseline (Derived from Master Specification)  
> **Input Document Verification Status:** **PENDING** — No SOP, sample customer tickets, Excel tracker template, or Region Instruction workbook were present in `d:\Projects\GCS_Automation_Tool` at the time of initial Phase 0 inspection.  
> **Constraint:** No business rules, Studio selectors, region codes, XML procedures, or customer-specific instructions have been fabricated. All empirical gaps awaiting source documents are tracked in [Open-Questions.md](./Open-Questions.md).

---

## 1. Executive Objective

The **GCS Automation Tool** automates the manual Global Content Synchronization (GCS) update workflow performed by internal WERCS UL employees inside each customer's WERCS GCS Studio.

**Initial Demonstration Scope (Phases 0–9 up to Rule Group Resync):**
1. Customer update job creation & document ingestion (ticket, tracker template, region instructions).
2. Customer ticket analysis, conflict detection, and human confirmation.
3. Customer classification gate (`eLite` vs. `Managed Services` vs. `Unknown`).
4. Customer Studio connection (URL allowlist validation, isolated Playwright browser context, manual MFA pause/resume, zero credential persistence).
5. Automated Pre-Check (`About → Version`, `Authoring → RegLoader/Browser`, `Subformat from GCS`, `Rule Group from GCS`) and Studio-authoritative region discovery.
6. Old Authoring Template Backup (`Authoring → Power Designer`).
7. Subformat from GCS Resync (non-Japan standard regions, item-by-item checkpoints, Force Resync approval gate, PCN deferral).
8. Rule Group from GCS Resync (non-Japan regions one at a time, Force Resync approval gate, category separation).
9. Japan Separate Controlled Workflow (excluded from standard loops; explicit instruction & safety gates).
10. Evidence collection, append-only audit log, progressive Excel tracker updates, and reporting.

**Out of Scope for Initial Implementation (Architected for Future Phases):**
- App Settings Update
- User RuleStream Updates
- Authoring Template Updates (post-Rule Group)
- Models, Testing, and Post-Checks
- PCN-specific Subformat execution (unless explicitly approved SOP is supplied and scoped)

---

## 2. End-to-End Business Workflow

```mermaid
flowchart TD
    A[1. Create Update Job & Upload Ticket, Tracker, Region Instructions] --> B[2. Analyze Ticket & Detect Conflicts]
    B --> C{3. Customer Classification Gate}
    C -->|Managed Services| C1[PAUSE: Route to PM Team]
    C -->|Unknown / Other| C2[PAUSE: Require Authorized Confirmation]
    C -->|eLite + Employee Verified| D[4. Connect to Customer Studio via Playwright]
    D --> E{MFA Required?}
    E -->|Yes| E1[PAUSE: Employee Completes MFA Manually] --> F
    E -->|No| F[5. Automated Pre-Check & Region Discovery]
    F --> G{Region Count Match & Pre-Check Approved?}
    G -->|Mismatch / Review Needed| G1[PAUSE: Employee Investigation & Approval] --> H
    G -->|Approved| H[6. Old Authoring Template Backup per Region]
    H --> I[7. Subformat from GCS Resync - Non-Japan Regions]
    I -->|If PCN Present| I1[Defer PCN Subformat Until After Rule Group]
    I --> J[8. Rule Group from GCS Resync - Non-Japan Regions]
    J --> K{PCN Deferred?}
    K -->|Yes| K1[Execute Approved PCN Procedure - Pending SOP]
    K -->|No| L[9. Japan Controlled Workflow Check]
    K1 --> L
    L --> M[10. Final Verification, Completed Tracker Export & Reports]
```

---

## 3. Standard Region Procedure (Non-Japan)

### 3.1 Studio as Authoritative Source for Regions
- The **Region Instruction Excel** is supporting context only and **must never** override Customer Studio.
- Regions are discovered dynamically from `Management → Import/Export → Import → Subformat from GCS` and `Management → Import/Export → Import → Rule Group from GCS`.
- Geographical regions must be separated from special configuration categories (`Global`, `Transportation`, `PCN`) using centrally configured, approved mappings.
- If detected geographical region count differs from the ticket's expected region count, the workflow pauses for employee investigation and approval.

### 3.2 Old Authoring Template Backup
- Navigation: `Authoring → Power Designer`
- For each applicable region:
  1. Select region and continue.
  2. Open Format/Subformat → Select New Subformat.
  3. Enter backup code per centrally configured SOP (`[PENDING SOP VALUE]`).
  4. Generate description in `Old_GHS_YR/MON/DATE` format.
  5. Copy from `GHS (Authoring)` and select `Create All` for Section IDs.
  6. Save, wait for completion, verify backup exists in Studio, capture evidence, and update tracker.

### 3.3 Subformat from GCS Resync
- Navigation: `Management → Import/Export → Import → Subformat from GCS`
- Process one region at a time, excluding Japan.
- Standard item order per region (subject to explicitly authorized customer ordering exceptions):
  1. `Supplement`
  2. `Reference`
  3. `Labels` (if present)
  4. `Reserved Data`
- **No Change / Force Resync Gate:** If an item's Action is `No Change`, pause and require explicit employee approval (`Approve Force Resync` / `Decline` / `Pause workflow`). Never Force Resync automatically.
- **Import Sequence (per approved item):**
  1. Verify Action is `Import`.
  2. Select `Check All Rebuild` → confirm Studio dialog with `OK`.
  3. Select `Check All Use Existing` → select `Complete`.
  4. Wait for processing → verify status becomes `Complete`.
  5. Select `Next` → select `Back to Import Content`.
  6. Verify Action becomes `No Change` and capture evidence.
- **Mandatory Checkpoints:**
  - Notify and wait for confirmation after `Supplement` (or if absent: `"[Region] does not contain Supplement."`).
  - Notify and wait for confirmation after `Reference`.
  - Notify and wait for confirmation after `Labels` (or if absent).
  - Notify and wait for approval after completing the entire region (`"[Region] Subformat resync has been completed."`) before moving to the next region.

### 3.4 Rule Group from GCS Resync
- Navigation: `Management → Import/Export → Import → Rule Group from GCS`
- Process one non-Japan region at a time; never advance to the next region automatically.
- Inspect Action → prompt on `No Change` for explicit Force Resync approval → verify Action becomes `Import` → execute `Check All Rebuild` (`OK`) → `Check All Use Existing` → `Complete` → verify `Complete` → `Next` → `Back to Import Content` → verify `No Change` → capture evidence → notify employee and await approval before next region.

---

## 4. Exceptions & Special Dependencies

### 4.1 Japan Controlled Exception
- **Japan must never be processed in the standard Subformat or Rule Group regional loop.**
- Detect Japan in Studio during Pre-Check, record status, and display separately.
- Without explicit authorized Japan instructions, status must be recorded as:
  `NOT_PROCESSED — EXPLICIT JAPAN INSTRUCTION REQUIRED`
- Sample tracker (`Japan_Steps`) references additional operations (cleanup, Japan-specific Subformats, reserved Japan Rule Groups, Rule Writer operations, and a potentially destructive SQL cleanup).
- Destructive SQL or Japan mutations must never run automatically and require:
  1. Approved Japan SOP (`[PENDING DOCUMENT]`).
  2. Verified backup.
  3. Explicit employee review and authorization.
  4. Policy & Studio permission verification.

### 4.2 PCN Ordering Dependency
- Company SOP rule: when PCN is present, **Rule Group resync must be completed before PCN Subformat resync**.
- During Subformat resync: detect PCN, record as **deferred**, complete Rule Group resync first, then return for PCN processing strictly under an approved PCN procedure (`[PENDING SOP DOCUMENT]`).
- Customer ticket example (non-universal) references: Poison Centre Rules and PCN groups (A), (B), (C) → Reserved Templates → PCND Subformat → PCNM Subformat. If a ticket sequence conflicts with company SOP, the workflow must pause for authorized review.

### 4.3 Customer Classification Gate
- `eLite`: Continue after employee verification of extracted ticket fields.
- `Managed Services`: Pause automatically and route to PM Team.
- `Unknown` / other classifications: Pause for authorized PM/customer confirmation or company-approved routing rule (`[PENDING POLICY DEFINITION]`).

---

## 5. Missing Source Documents Required to Finalize Phase 0

1. GCS Update Process Work Flow SOP (Word/PDF)
2. Representative Customer Ticket Samples (PDF, DOCX, XLSX, Images/Screenshots)
3. Actual Customer Tracker Template (`.xlsx`)
4. Region Instruction Document (`.xlsx`)
5. Japan-specific SOP and PCN-specific SOP (if separate)
