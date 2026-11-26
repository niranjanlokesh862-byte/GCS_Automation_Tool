# Business Rules — GCS Automation Tool

> **Document Status:** Phase 0 Baseline  
> **Principle:** All rules below are strictly derived from the project specification. Rules marked `[PENDING SOP / POLICY CONFIRMATION]` must be confirmed before automation execution in later phases. Business rule values must live in centralized configuration/database tables, never hardcoded in C# or TypeScript.

---

## 1. Core Authoritative & Safety Rules

| Rule ID | Category | Rule Statement | Enforcement Point |
|---|---|---|---|
| **BR-001** | Source of Truth | Customer Studio is the sole authoritative source for available regions. Region Instruction Excel is supporting input only and must never override Studio discovery. | Module 4, Module 6 |
| **BR-002** | Region Mismatch | If discovered geographical region count != ticket expected region count, pause workflow immediately and require employee investigation & approval. | Module 4, Module 6 |
| **BR-003** | Category Separation | Do not classify `Global`, `Transportation`, or `PCN` as geographical regions. Use configurable category mapping rules. | Module 4, Module 10 |
| **BR-004** | No Auto-Force Resync | If an item's Action is `No Change`, pause and request explicit employee approval. Never execute Force Resync automatically. | Module 8, Module 10 |
| **BR-005** | Japan Isolation | Never include Japan in standard Subformat or Rule Group regional loops. Record `NOT_PROCESSED — EXPLICIT JAPAN INSTRUCTION REQUIRED` unless explicit authorized instructions exist. | Module 8, Module 9, Module 10 |
| **BR-006** | Japan Destructive SQL | Never execute destructive SQL automatically. Require approved Japan SOP, verified backup, explicit employee authorization, and policy/permission validation. | Module 9 |
| **BR-007** | PCN Dependency | When PCN is present, defer PCN Subformat during standard Subformat resync; complete applicable Rule Group resync first, then process PCN using only the approved PCN procedure. | Module 8, Module 10 |
| **BR-008** | Ticket vs SOP Conflict | If a customer ticket's requested order/instructions conflict with approved company SOP, pause and request authorized review; never guess. | Module 2, Module 10 |
| **BR-009** | Customer Classification | `eLite`: proceed after employee verification. `Managed Services`: pause and route to PM Team. `Unknown`/other: pause for authorized confirmation/policy routing. | Module 2 |
| **BR-010** | Single-Region Pacing | Process one region at a time. Never automatically start the next region after completion; wait for explicit employee approval. | Module 8, Module 10 |
| **BR-011** | No Timeout Auto-Approval | If an employee does not respond to an approval prompt, remain paused indefinitely. Never auto-approve on timeout. | Module 11 |
| **BR-012** | Verified Completion Only | Never mark any backup, import, or tracker item complete based solely on button clicks; read and verify the final Studio status (`Complete` / `No Change`). | Module 7, 8, 10, 12 |
| **BR-013** | Missing Record Caution | A missing or inaccessible Studio record must be marked `NOT_VERIFIED` or `PENDING_REVIEW`, not automatically interpreted as absent. | Module 6 |
| **BR-014** | Safe Recovery & Idempotency | Do not blindly retry a Studio import after browser disconnect; reconcile actual Studio state first and track `ExecutionAttempts`. | Module 16 |
| **BR-015** | Environment Concurrency | Allow at most one active update job per Customer Studio environment unless concurrent execution is explicitly approved. | Module 16 |
| **BR-016** | Credential Hygiene | Never store passwords, OTPs, session cookies, or tokens in SQL Server, tracker workbooks, logs, screenshots, or SignalR messages. Clear volatile memory on job end/expiry/cancel. | Module 5, 12, 17 |
| **BR-017** | Original File Immutability | Never overwrite original uploaded tickets, tracker templates, or region instruction files. | Module 1, 3 |

---

## 2. Standard Subformat Item Order & Checkpoint Rules

1. **Standard Item Sequence per Non-Japan Region:**
   1. `Supplement` (if absent → notify `"[Region] does not contain Supplement."` & wait for confirmation)
   2. `Reference`
   3. `Labels` (if present; if absent → notify & wait for confirmation)
   4. `Reserved Data`
2. **Per-Item Notification:** After each item completes (`Action == No Change` verified), notify employee (`"[Region] [Item] has been resynced."`) and wait for confirmation before next item.
3. **Per-Region Notification:** After all applicable items in the region complete, notify (`"[Region] Subformat resync has been completed."`) and wait for approval before next region.

---

## 3. Rules Pending Company Input Documents

- **BR-P01:** Exact SOP backup code and exact date formatting convention for `Old_GHS_YR/MON/DATE` (e.g., 2-digit vs 4-digit year, zero-padding). `[PENDING SOP]`
- **BR-P02:** Exact policy when employee clicks `Decline` on Force Resync (skip item vs pause job). `[PENDING SOP / POLICY]`
- **BR-P03:** Approved routing rules for customer classifications other than `eLite` and `Managed Services`, plus PM Team escalation destination. `[PENDING POLICY]`
- **BR-P04:** Approved PCN-specific Subformat procedure and exact SOP ordering rules. `[PENDING SOP]`
- **BR-P05:** Approved Japan SOP, cleanup criteria, and Rule Writer procedures. `[PENDING JAPAN SOP]`
- **BR-P06:** Approved Studio version expectations per environment/ticket and quarter comparison rules. `[PENDING SOP / TRACKER]`
