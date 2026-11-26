# Studio Navigation Mapping — GCS Automation Tool

> **Document Status:** Phase 0 Baseline (Logical Navigation Only)  
> **Important Rule:** No CSS selectors, XPath expressions, DOM element IDs, frame names, or button coordinates have been invented. All technical selectors must be inspected and validated against an approved non-production WERCS GCS Studio environment or official SOP screenshots before Phase 3+ implementation.

---

## 1. Documented Studio Navigation Paths

| Module | Logical Page Object | Studio Navigation Path | Purpose | Selector Verification Status |
|---|---|---|---|---|
| Connection | `LoginPage` | Customer Studio Base URL | Credential entry & login submission | `[PENDING STUDIO INSPECTION]` |
| Connection | `StudioHomePage` | Post-login landing / MFA completion | Verify authenticated Studio session | `[PENDING STUDIO INSPECTION]` |
| Pre-Check 6.1 | `AboutVersionPage` | `? → About → Version` | Read Studio version and patch | `[PENDING STUDIO INSPECTION]` |
| Pre-Check 6.2 | `RegLoaderPage` | `Authoring → RegLoader/Browser` | Read ChemAdvisor quarter/release | `[PENDING STUDIO INSPECTION]` |
| Backup (Mod 7) | `PowerDesignerPage` | `Authoring → Power Designer` | Create `Old_GHS_YR/MON/DATE` backup subformat | `[PENDING STUDIO INSPECTION]` |
| Subformat (Mod 6.3, 8) | `SubformatFromGcsPage` | `Management → Import/Export → Import → Subformat from GCS` | Discover regions, filter, inspect Action, import | `[PENDING STUDIO INSPECTION]` |
| Rule Group (Mod 6.4, 10) | `RuleGroupFromGcsPage` | `Management → Import/Export → Import → Rule Group from GCS` | Discover regions/wizards, inspect Action, import | `[PENDING STUDIO INSPECTION]` |
| Shared Import Flow | `ImportWorkflowPage` | Sub-workflow inside Subformat / Rule Group imports | `Check All Rebuild` → `OK` → `Check All Use Existing` → `Complete` → `Next` → `Back to Import Content` | `[PENDING STUDIO INSPECTION]` |

---

## 2. Logical UI Actions Requiring Empirical Verification in Test Studio

1. **Login & MFA Detection (`LoginPage`):**
   - Exact URL/DOM indicators distinguishing standard login, SSO redirect, MFA challenge, invalid credentials, and session timeout.
2. **Filter Procedure (`SubformatFromGcsPage` / `RuleGroupFromGcsPage`):**
   - Exact region selector control (dropdown/grid), `Description` filter operator (`Contains`), and item identification (`Supplement`, `Reference`, `Labels`, `Reserved Data`).
3. **Force Resync Action (`SubformatFromGcsPage` / `RuleGroupFromGcsPage`):**
   - Exact Studio UI mechanism to trigger Force Resync when `Action == "No Change"` and confirm `Action` transitions to `"Import"`.
4. **Dialog Handling (`ImportWorkflowPage`):**
   - Whether `Check All Rebuild` confirmation is a native browser `alert`/`confirm` dialog, an HTML modal, or an iframe popup.
5. **Asynchronous Processing Indicator:**
   - Exact DOM indicator showing import job execution is in progress vs. `Complete`, and safe polling/wait strategy without arbitrary sleeps.
6. **Unexpected Page / Error Detection:**
   - Global error banner / session expired page patterns that must trigger immediate halt, diagnostic screenshot capture, and human review.
