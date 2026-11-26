# Open Questions & Missing Dependencies — GCS Automation Tool

> **Document Status:** Phase 0 Initial Inspection  
> **Critical Finding:** At Phase 0 start, the workspace `d:\Projects\GCS_Automation_Tool` contained **no input documents**. All missing documents and unresolved technical/business questions are logged below so nothing is guessed or fabricated.

---

## 1. Missing Project Input Documents (Blocking Detailed Extraction)

| # | Expected Input Document | Impact of Absence | Needed For |
|---|---|---|---|
| **DOC-01** | GCS Update Process Work Flow SOP (Word / PDF) | Cannot verify exact SOP backup codes, Force Resync click sequence, filter strings, or official PCN/exception order. | `Business-Workflow-Analysis.md`, `Business-Rules.md`, Phases 5–8 |
| **DOC-02** | Customer Ticket Samples (PDF, DOCX, XLSX, Images) | Cannot design field-specific parsers, OCR/table extraction heuristics, or conflict scenarios against real templates. | Phase 2 Ticket Analysis |
| **DOC-03** | Customer Tracker Template (`.xlsx`) | Cannot map exact column headers, hidden sheet schemas (`_lists`, `_jurisdictions`, `_quarters`), formulas, data validation rules, or target cells. | `Tracker-Data-Dictionary.md`, Phase 2, Phase 9 |
| **DOC-04** | Region Instruction Document (`.xlsx`) | Cannot map supporting region instructions or cross-reference formats. | `Tracker-Data-Dictionary.md`, Phase 2, Phase 4 |
| **DOC-05** | Japan-Specific SOP / Additional GCS Procedures | Cannot define Japan Rule Writer, reserved Rule Groups, or cleanup approval checks safely. | Phase 8 Japan Workflow |
| **DOC-06** | Approved Non-Prod Test Studio / Screenshots | Cannot inspect DOM structure or write verified Playwright selectors. | `Studio-Navigation-Mapping.md`, Phases 3–8 |

---

## 2. Business & Functional Open Questions

1. **OQ-01 (Backup Code & Format):** What exact code must be entered in `Authoring → Power Designer → New Subformat`, and what exact date format is `Old_GHS_YR/MON/DATE` (e.g., `Old_GHS_26/11/26` vs `Old_GHS_2026/11/26` vs `Old_GHS_26/NOV/26`)?
2. **OQ-02 (Force Resync Procedure & Decline Policy):** What is the exact Studio UI action to perform Force Resync when Action is `No Change`, and when an employee clicks **Decline**, should the item be skipped (recorded as declined) or should the job remain paused?
3. **OQ-03 (Managed Services Routing):** When a ticket is classified as `Managed Services`, what exact notification/handoff mechanism does the PM Team require (in-app queue, email/Teams webhook, Jira/ServiceNow ticket update)? Who are the authorized PM approvers for `Unknown` classifications?
4. **OQ-04 (PCN Official SOP):** What is the company-approved PCN Subformat procedure after Rule Group resync completes, and how should conflicts between SOP order and customer-specific ticket order be adjudicated?
5. **OQ-05 (Japan Procedure & SQL Scope):** Which exact steps in `Japan_Steps` are in scope for automated assistance vs. manual execution, and does the application have database access for Japan cleanup or is SQL strictly executed externally by DBAs/authorized staff?
6. **OQ-06 (Region Classification Mapping):** What is the complete list of non-geographical configuration categories in Studio (e.g., `Global`, `Transportation`, `PCN`, others) across both Subformat and Rule Group screens?
7. **OQ-07 (Tracker Cell Values):** What exact status strings or dropdown values from `_lists` must be written into `Tracker` and `Pre_Checks` cells when an item completes, is absent (e.g., missing `Supplement` or `Labels`), is declined, or is deferred?
8. **OQ-08 (Expected Studio Version):** Where is the "approved expected Studio version/patch" sourced from during Pre-Check 6.1 (ticket field, centralized admin table, or release matrix)?

---

## 3. Infrastructure, Security & Architecture Open Questions

9. **OQ-09 (.NET 9 End-of-Support Risk):** .NET 9 has reached end of support. Does company InfoSec/Architecture approve deploying on .NET 9 for this internal tool, or should a future LTS upgrade plan be documented alongside the .NET 9 build?
10. **OQ-10 (Company Authentication Standard):** Which company-approved identity provider is used internally (Entra ID / OIDC, Active Directory / Windows Auth, Ping/Okta)? What RBAC roles exist (e.g., `Operator`, `SeniorReviewer`, `PM`, `Admin`)?
11. **OQ-11 (Malware Scanning Engine):** Which company-approved antivirus/malware scanning integration (e.g., ClamAV, Windows Defender API, ICAP server) must validate uploaded ticket/tracker files?
12. **OQ-12 (Approved Studio URL Allowlist):** How are approved customer Studio URLs/IP ranges maintained (Admin UI database table, DNS pattern allowlist, internal network CIDR rules)?
13. **OQ-13 (Attachment & Evidence Retention):** What are the company retention durations and storage targets (internal file share vs SQL/object storage) for original uploads, generated trackers, screenshots, and append-only audit logs?
14. **OQ-14 (Playwright Worker Hosting):** Will `GcsAutomation.AutomationWorker` run as a Windows Service alongside IIS-hosted `WebApi`, and does the host allow outbound access to internal/customer Studio environments?
