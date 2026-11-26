# Tracker Data Dictionary — GCS Automation Tool

> **Document Status:** Phase 0 Skeleton (Awaiting Actual Workbook Files)  
> **Inspection Finding:** Neither the Customer Tracker Template (`.xlsx`) nor the Region Instruction Excel (`.xlsx`) was present in `d:\Projects\GCS_Automation_Tool` during Phase 0 inspection.  
> **Design Rule:** All worksheet names, column headers, formulas, hidden sheets, dropdowns, and cell coordinates below reflect **only** what is documented in the project specification as a sample structure. The implementation **must** discover workbook schemas dynamically and use configurable mappings rather than hardcoding sheet names or cell positions.

---

## 1. Sample Workbook Structure (Reported in Specification — Unverified Against Actual `.xlsx`)

| Worksheet Name | Visibility | Role (Expected) | Inspection Status |
|---|---|---|---|
| `_lists` | `[PENDING INSPECTION — Likely Hidden]` | Lookup lists / data validation sources | Pending actual `.xlsx` |
| `_jurisdictions` | `[PENDING INSPECTION — Likely Hidden]` | Jurisdiction / region reference codes | Pending actual `.xlsx` |
| `_quarters` | `[PENDING INSPECTION — Likely Hidden]` | Release quarter lookup values | Pending actual `.xlsx` |
| `Overview` | `[PENDING INSPECTION]` | Job/customer summary metadata | Pending actual `.xlsx` |
| `Pre_Checks` | `[PENDING INSPECTION]` | Pre-check verification outcomes | Pending actual `.xlsx` |
| `Tracker` | Visible (Primary) | Main region-by-region step tracking matrix | Pending actual `.xlsx` |
| `App Settings Update` | `[PENDING INSPECTION]` | Future phase — out of initial demo scope | Pending actual `.xlsx` |
| `Rulestream_Updates` | `[PENDING INSPECTION]` | Future phase — out of initial demo scope | Pending actual `.xlsx` |
| `Client_Customization` | `[PENDING INSPECTION]` | Customer-specific customization notes | Pending actual `.xlsx` |
| `Japan_Steps` | `[PENDING INSPECTION]` | Separate Japan-specific procedures & cleanup | Pending actual `.xlsx` |
| `Global Resync` | `[PENDING INSPECTION]` | Global resync tracking | Pending actual `.xlsx` |

---

## 2. Main `Tracker` Worksheet — Expected Logical Fields (Initial Scope Highlighted)

| Logical Field | In Initial Demo Scope? | Dynamic Mapping Target | Notes |
|---|---|---|---|
| Jurisdiction | Yes | Configurable column lookup | Mapped from Studio-discovered regions |
| Current quarter content | Yes | Configurable column lookup | Verified against ticket / Pre-Check |
| Updated quarter content | Yes | Configurable column lookup | Target requested quarter |
| Old authoring template backup | Yes | Configurable column lookup | Updated only after Studio verification |
| RuleStream ID | `[PENDING INSPECTION]` | Configurable column lookup | Never hardcode customer RuleStream IDs |
| Supplement resync | Yes | Configurable column lookup | Updated after verified completion / absent ack |
| Reference/Data resync | Yes | Configurable column lookup | Updated after verified completion |
| Rule Group resync | Yes | Configurable column lookup | Updated region-by-region after verification |
| App settings update | No (Future Phase) | Reserved mapping | Do not auto-populate as complete |
| User RuleStream updates | No (Future Phase) | Reserved mapping | Do not auto-populate as complete |
| Authoring template updates | No (Future Phase) | Reserved mapping | Do not auto-populate as complete |
| Models | No (Future Phase) | Reserved mapping | Do not auto-populate as complete |
| Testing | No (Future Phase) | Reserved mapping | Do not auto-populate as complete |
| Post-checks | No (Future Phase) | Reserved mapping | Do not auto-populate as complete |

---

## 3. Region Instruction Excel (`.xlsx`)

| Attribute | Status |
|---|---|
| Worksheet names | `[PENDING REGION_INSTRUCTION.XLSX]` |
| Column headers | `[PENDING REGION_INSTRUCTION.XLSX]` |
| Jurisdiction / region mapping rules | `[PENDING REGION_INSTRUCTION.XLSX]` |
| Special handling notes | `[PENDING REGION_INSTRUCTION.XLSX]` |

> **Mandatory Rule:** Region Instruction Excel is supporting reference input only. It must **never** override the region list discovered live from Customer Studio.

---

## 4. Tracker Preservation Rules

When writing a completed tracker copy:
1. Clone the original immutable uploaded `.xlsx` file; never overwrite the original upload.
2. Preserve all hidden worksheets, formulas, cell styles, borders, number formats, and Excel Data Validation lists.
3. Never overwrite formula cells with static values unless explicitly configured by an approved mapping rule.
4. Record every modified cell (`Worksheet`, `CellAddress`, `OldValue`, `NewValue`, `WorkflowStep`, `Timestamp`) in the `TrackerUpdates` table.
