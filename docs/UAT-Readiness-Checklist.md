# UAT & Production Readiness Checklist — GCS Automation Tool

> **Important:** Automated MockStudio & integration tests validate all architectural invariants, safety gates, and UI workflows in isolated test environments. Final **Production Go-Live** also requires empirical UAT validation against company SOPs, real sample files, and an approved non-production Customer Studio (`DOC-01` through `DOC-06` in [Open-Questions.md](file:///d:/Projects/GCS_Automation_Tool/docs/Open-Questions.md)).

---

## 1. Mandatory 25-Scenario Enterprise Verification Matrix

| # | Scenario | Automated Verification | UAT Empirical Check Required |
|---|---|---|---|
| 1 | Upload multiple ticket formats (`PDF`, `DOCX`, `XLSX`, images, `.txt`) | `Phase2DocumentTests` (`FileSecurityValidator`, `TicketParsers`) | Verify with real `DOC-02` customer tickets |
| 2 | Upload spoofed/invalid extension or unavailable malware scanner | `Phase2DocumentTests`, `Phase10EnterpriseTests` | Test with company AV/ICAP endpoint |
| 3 | Immutable SHA-256 original upload preservation & read-only enforcement | `Phase2DocumentTests`, `Phase10EnterpriseTests` | Confirm ACLs on server file share |
| 4 | Dynamic `.xlsx` discovery (visible, hidden, very-hidden sheets, headers) | `Phase2DocumentTests.ClosedXmlTrackerService_Discovers_Hidden_Sheets_Formulas_And_Validations` | Test with real `DOC-03` tracker workbook |
| 5 | Formula & data-validation preservation across progressive milestone writes | `Phase10EnterpriseTests.Workbook_Chain_Preserves_Hidden_Sheets_Formulas_Validations_And_Immutable_Original` | Open completed `.xlsx` in Excel desktop |
| 6 | Ticket field extraction conflict detection & human resolution | `Phase2DocumentTests` | Review conflict highlights in UI |
| 7 | Customer Classification Gate: `Managed Services` routes to PM Team & blocks Studio | `DomainAndSecurityTests`, `Phase3StudioConnectionTests` | Confirm PM notification workflow (`OQ-03`) |
| 8 | Customer Classification Gate: `Unknown` pauses for confirmation; `eLite` requires confirmation | `DomainAndSecurityTests` | Verify RBAC role enforcement |
| 9 | SSRF/URL validation allows approved private Studio hosts & blocks metadata/unlisted URLs | `Phase3StudioConnectionTests.StudioUrlValidator_Allows_Allowlisted_Private_IP_And_Blocks_Metadata_And_Unlisted_Hosts` | Test with real Studio URLs |
| 10 | Volatile protected-memory credential storage & clearing after submit/cancel | `FoundationIntegrationTests`, `Phase3StudioConnectionTests`, `PlaywrightStudioConnectionTests` | Verify SQL & logs contain zero secrets |
| 11 | Playwright manual MFA detection, pause, and resume in SAME browser context | `PlaywrightStudioConnectionTests`, `PlaywrightEndToEndTests` | Test against real MFA prompt on non-prod Studio |
| 12 | Pre-Check reads Studio Version, ChemAdvisor quarter, Subformat, Rule Group from Studio | `Phase4PreCheckTests`, `PlaywrightPreCheckTests`, `PlaywrightEndToEndTests` | Calibrate selectors via Admin UI against `DOC-06` |
| 13 | Pre-Check category separation (`Geographical` vs `Global`/`Transportation`/`PCN`/`Japan`) | `Phase4PreCheckTests` | Verify custom categories (`OQ-06`) |
| 14 | Studio vs Ticket region count mismatch pause & Pre-Check Approval gate | `Phase4PreCheckTests` | Verify operator approval flow |
| 15 | Inaccessible Studio screen reports `NOT_VERIFIED` (never assumed absent) | `Phase4PreCheckTests.PreCheckService_Marks_Inaccessible_Screens_As_NotVerified_Never_Absent` | Simulate restricted Studio permission |
| 16 | Old Authoring Template Backup via Power Designer + Studio verification + tracker update | `Phase5BackupTests`, `PlaywrightBackupTests`, `PlaywrightEndToEndTests` | Confirm SOP backup code & date format (`OQ-01`) |
| 17 | Subformat Resync strict order (`Supplement -> Reference -> Labels -> Reserved Data`) | `Phase6SubformatTests` | Confirm real Studio row labels |
| 18 | Subformat/Rule Group `No Change` -> Force Resync explicit human approval + `Complete -> No Change` verify | `Phase6SubformatTests`, `PlaywrightSubformatTests`, `Phase7RuleGroupTests`, `PlaywrightRuleGroupTests` | Verify on non-prod Studio |
| 19 | Missing Subformat item (e.g., `Supplement`/`Labels`) notification & checkpoint continuation | `Phase6SubformatTests` | Test missing item in non-prod Studio |
| 20 | PCN Subformat deferred until Rule Group resync completes + SOP conflict pause | `Phase6SubformatTests`, `Phase7RuleGroupTests` | Confirm PCN procedure (`OQ-04`) |
| 21 | Single-region-at-a-time processing & inter-region approval gates | `Phase6SubformatTests`, `Phase7RuleGroupTests` | Verify SignalR live inbox behavior |
| 22 | Japan exclusion + `NOT_PROCESSED` default + 4-gate destructive SQL protection | `DomainAndSecurityTests`, `Phase8JapanWorkflowTests`, `PlaywrightRuleGroupTests` | Confirm Japan SOP rules (`OQ-05`) |
| 23 | Browser disconnect reconciliation & idempotent replay prevention | `Phase6SubformatTests`, `Phase10EnterpriseTests.Disconnect_Recovery_And_Idempotency_Prevent_Blind_Duplicate_Mutation` | Kill browser mid-import during UAT |
| 24 | Single-active-job-per-environment lock & Fail-Closed Production Auth | `PlaywrightEndToEndTests`, `Phase10EnterpriseTests` | Attempt parallel jobs against same Studio |
| 25 | Finalized completed tracker, 8 reports, masked evidence, append-only `AuditEvents` & CSV export | `FoundationIntegrationTests`, `Phase9ReportingTests` | Review exported zip/CSV with QA team |

---

## 2. Production Sign-Off Checklist

- [x] `.NET 10 LTS` Migration Completed (Targets Microsoft Long Term Support through November 2028; `runtimeLtsSupported: true`)
- [ ] `DOC-01`..`DOC-06` supplied and selector profiles / SOP codes configured in Administration UI (`OQ-01`..`OQ-08`)
- [ ] Company OIDC / Identity headers & RBAC roles verified (`AllowDevelopmentHeaderAuth = false`) (`OQ-10`)
- [ ] Company Malware Scanner endpoint configured (`RequireMalwareScanner = true`) (`OQ-11`)
- [ ] SQL Server `001_InitialCreate.sql` + `001_DefaultConfigurationTemplates.sql` applied & backup/restore drill passed
- [ ] Approved non-prod Customer Studio E2E UAT run signed off by Operations & QA
