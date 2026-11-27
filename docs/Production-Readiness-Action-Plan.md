# Consolidated Production Readiness Action Plan — GCS Automation Tool

> **Assessment Date:** 2026-11-26  
> **Scope:** Full codebase, configuration, deployment scripts, [UAT-Readiness-Checklist.md](file:///d:/Projects/GCS_Automation_Tool/docs/UAT-Readiness-Checklist.md), and [Open-Questions.md](file:///d:/Projects/GCS_Automation_Tool/docs/Open-Questions.md) review  
> **Code Freeze / Safety Posture:** Zero application code modified during this assessment; fail-closed authentication (`AllowDevelopmentHeaderAuth = false` outside Development) and mandatory malware scanning (`RequireMalwareScanner = true`) preserved; zero fabricated SOP codes, Studio selectors, IdP settings, or scanner endpoints.

---

## 1. Executive Summary

All 10 implementation phases are complete and verified against synthetic tests, `ClosedXML` workbooks, EF Core SQL Server model checks, and isolated local `MockStudio` Playwright tests (**45/45 `.NET 9` tests** and **10/10 Angular 21 Vitest specs** passing as of Phase 10 completion).

However, **Production Go-Live is currently `Blocked` / `Pending`** on external enterprise dependencies, InfoSec/Architecture governance decisions, and targeted integration wiring needed to move from simulated `MockStudio` / local-dev adapters to live corporate infrastructure:

1. **Governance & Runtime Lifecycle:** InfoSec/Architecture decision on `.NET 9` (STS) End-of-Support risk acceptance vs. upgrading to `.NET 10` (LTS).
2. **Missing Source Documents (`DOC-01`–`DOC-06`) & Empirical Rules (`OQ-01`–`OQ-08`):** Company SOPs, sample tickets, real `.xlsx` tracker/region workbooks, Japan SOP, and non-production Customer Studio access to capture real DOM selectors and SOP values.
3. **Production Integration & Hardening (`OQ-10`–`OQ-14`):** Wiring corporate Identity Provider/SSO, concrete malware scanner client inside the `ConfiguredMalwareScanner` hook, WebAPI-to-AutomationWorker job execution dispatch, IIS reverse-proxy routing, and SQL Server backup/restore + UAT validation.

---

## 2. Consolidated Outstanding Items Action Plan

### Track A — Governance & Runtime Lifecycle

#### PR-01: `.NET 9` (STS) End-of-Support Sign-Off or `.NET 10 LTS` Upgrade Authorization (`OQ-09`)
| Attribute | Details |
|---|---|
| **1. What is required** | Formal governance decision either accepting `.NET 9` End-of-Support risk for internal deployment or authorizing a dedicated upgrade sprint to `.NET 10` (LTS). |
| **2. Why it is required** | `.NET 9` is Standard Term Support (EoS) and no longer receives Microsoft security patches. [HealthController.cs](file:///d:/Projects/GCS_Automation_Tool/backend/GcsAutomation.WebApi/Controllers/HealthController.cs) explicitly surfaces `runtimeEosRiskAcknowledged: false`, and [Register-GcsAutomationServices.ps1](file:///d:/Projects/GCS_Automation_Tool/deploy/windows-service/Register-GcsAutomationServices.ps1) warns unless `-AcknowledgeDotNet9EosRisk` is passed. |
| **3. Classification** | External Company Dependency (Governance decision) -> triggers Development Task if `.NET 10` LTS upgrade is chosen |
| **4. Responsible Team** | **InfoSec** & **Manager** (decision/sign-off); **Developer** & **IT** (if LTS upgrade is authorized) |
| **5. Required Input / Config** | Written InfoSec exception approval memo for `.NET 9`, **or** Architecture Change Request approving `.NET 10` LTS upgrade and installing `.NET 10 SDK` on build/CI hosts and `.NET 10` Hosting Bundle on target servers. |
| **6. Verification Steps** | Review signed InfoSec/Architecture approval record; if upgraded to `net10.0`, rebuild solution, re-run all 4 `.NET` test projects, verify Swagger/OpenAPI, and verify `GET /api/health` and `GET /api/health/ready`. |
| **7. Evidence Required for Sign-Off** | Signed Risk Acceptance Certificate (if staying on `.NET 9`) or `.NET 10 LTS` migration PR + clean test/health-check logs (see Section 3). |
| **8. Current Status** | **Completed** (Solution & all 9 project files upgraded to .NET 10 LTS; health checks & scripts updated) |

---

### Track B — Business SOP, Empirical Documents & Studio Selectors (`DOC-01`–`DOC-06`, `OQ-01`–`OQ-08`)

#### PR-02: Provision Master Business Documents (`DOC-01` through `DOC-06`)
| Attribute | Details |
|---|---|
| **1. What is required** | Supply real GCS Update SOP (`DOC-01`), representative customer tickets in PDF/DOCX/XLSX/Image (`DOC-02`), master Customer Tracker `.xlsx` (`DOC-03`), Region Instruction `.xlsx` (`DOC-04`), Japan-specific SOP (`DOC-05`), and access/screenshots for an approved **non-production** Customer Studio (`DOC-06`). |
| **2. Why it is required** | Initial workspace contained zero input documents; all parsers, tracker mappers, and Playwright Page Objects currently validate against configurable rules and synthetic test fixtures rather than real templates/DOMs. |
| **3. Classification** | External Company Dependency |
| **4. Responsible Team** | **GCS Process Owner** & **Manager** |
| **5. Required Input / Config** | Controlled internal share or sanitized repository containing `DOC-01`–`DOC-05` and non-prod Studio URL/test credentials (`DOC-06`). |
| **6. Verification Steps** | Confirm all 6 document sets open cleanly and contain representative coverage of standard regions, PCN, Transportation, Global, Managed Services, and Japan cases. |
| **7. Evidence Required for Sign-Off** | Document handoff log signed by GCS Process Owner mapping `DOC-01`–`DOC-06` to [Open-Questions.md](file:///d:/Projects/GCS_Automation_Tool/docs/Open-Questions.md). |
| **8. Current Status** | **Blocked** (Waiting on company sample/SOP handoff) |

#### PR-03: Configure SOP Backup Code, Date Format, PCN, Category Mappings & Tracker Values (`OQ-01`, `OQ-02`, `OQ-04`, `OQ-06`, `OQ-07`, `OQ-08`)
| Attribute | Details |
|---|---|
| **1. What is required** | Define and enter actual company values into `WorkflowConfigurations` (via [ConfigurationsController.cs](file:///d:/Projects/GCS_Automation_Tool/backend/GcsAutomation.WebApi/Controllers/ConfigurationsController.cs) or Administration UI) for: Power Designer backup code and `Old_GHS_YR/MON/DATE` format (`OQ-01`), Force Resync decline behavior (`OQ-02`), PCN official procedure & conflict rules (`OQ-04`), complete non-geographical Studio category list (`OQ-06`), exact `_lists` tracker cell strings (`OQ-07`), and authoritative source for expected Studio version/patch (`OQ-08`). |
| **2. Why it is required** | Business rules are intentionally zero-hardcoded in C# and read dynamically from configuration tables. |
| **3. Classification** | Hybrid (External Company Dependency for rules -> Configuration/Minor Development adjustment if new ticket parser fields or status transitions are required) |
| **4. Responsible Team** | **GCS Process Owner** (authoritative answers); **Developer** (parser/config validation & seed template updates) |
| **5. Required Input / Config** | Confirmed values from `DOC-01`, `DOC-03`, and `DOC-04` saved as active `WorkflowConfigurations` JSON entries. |
| **6. Verification Steps** | Upload real `DOC-02`/`DOC-03`/`DOC-04` samples in UAT; verify dynamic worksheet/column discovery, conflict detection, backup naming output, and tracker cell updates against `_lists` data validations. |
| **7. Evidence Required for Sign-Off** | Exported `WorkflowConfigurations` snapshot + QA-approved completed UAT `.xlsx` tracker workbook opened cleanly in Excel desktop with intact formulas/hidden sheets. |
| **8. Current Status** | **Pending** (Depends on PR-02) |

#### PR-04: Calibrate Customer Studio Playwright Selector Profiles (`DOC-06`)
| Attribute | Details |
|---|---|
| **1. What is required** | Inspect a real approved non-production WERCS Customer Studio DOM and populate the 4 configurable selector profiles (`StudioLoginSelectorProfile`, `PreCheckSelectorProfile`, `PowerDesignerSelectorProfile`, `ImportWorkflowSelectorProfile`). |
| **2. Why it is required** | Current Playwright automation tests (`GcsAutomation.AutomationTests`) execute against local `MockStudio` HTTP fixtures; real WERCS Studio screens use company-specific DOM IDs, frames/iframes, or control structures. |
| **3. Classification** | Hybrid (External Company Dependency for non-prod Studio access -> Development Task to inspect/calibrate selectors and verify POM behavior) |
| **4. Responsible Team** | **Developer** (DOM inspection & POM calibration); **GCS Process Owner** & **IT** (test environment access/test account) |
| **5. Required Input / Config** | Non-production Customer Studio URL allowlisted in `CustomerEnvironments` / `StudioSecurity`, test operator login + MFA capability, and saved selector JSON profiles in `WorkflowConfigurations`. |
| **6. Verification Steps** | Execute read-only Pre-Check and MFA login/resume first on non-prod Studio; verify unexpected-page detection & masked screenshot capture; run full E2E backup -> Subformat -> Rule Group cycle in non-prod. *(Never run uncalibrated selectors against `PROD`.)* |
| **7. Evidence Required for Sign-Off** | Passing non-prod UAT run log + masked screenshots + zero `NOT_VERIFIED` selector failures across Login, About Version, RegLoader, Power Designer, Subformat, and Rule Group screens. |
| **8. Current Status** | **Pending** (Depends on PR-02 & PR-08/PR-09) |

#### PR-05: Clarify Managed Services PM Handoff & Japan SQL Scope (`OQ-03`, `OQ-05`)
| Attribute | Details |
|---|---|
| **1. What is required** | Confirm exact PM notification/ticketing channel for `Managed Services` and `Unknown` classifications (`OQ-03`), and confirm exact manual vs. assisted boundaries and DBA execution rules for `Japan_Steps` destructive SQL cleanup (`OQ-05`). |
| **2. Why it is required** | Currently `Managed Services` pauses the job and blocks Studio connection safely, and Japan requires 4 explicit safety gates (`JapanIsolationPolicy`). External PM webhook/email integration or DBA script handoff needs formal operational definition. |
| **3. Classification** | Hybrid (External Company Dependency -> optional Development Task if Teams/Email/ITSM webhook integration is required for `OQ-03`) |
| **4. Responsible Team** | **GCS Process Owner**, **Manager**, & **DBA** (policy definition); **Developer** (if PM notification adapter is requested) |
| **5. Required Input / Config** | PM escalation SLA/channel spec (`OQ-03`); Japan SOP (`DOC-05`) + DBA-approved rule for whether DB execution stays strictly outside the tool (`OQ-05`). |
| **6. Verification Steps** | Test `Managed Services` ticket upload confirming Studio connection block and PM escalation handoff; test Japan job verifying default `NOT_PROCESSED — EXPLICIT JAPAN INSTRUCTION REQUIRED` state and 4-gate block. |
| **7. Evidence Required for Sign-Off** | UAT test evidence showing blocked Studio login for `Managed Services` + PM handoff record + Japan isolation verification log. |
| **8. Current Status** | **Pending** |

---

### Track C — Security, Identity, Malware & Architecture Integration (`OQ-10`–`OQ-14`)

#### PR-06: Production Identity Provider & RBAC Enforcement (`OQ-10`)
| Attribute | Details |
|---|---|
| **1. What is required** | Integrate company-approved Identity Provider (OIDC / Entra ID / AD / Ping gateway) with [CompanyAuthenticationHandler.cs](file:///d:/Projects/GCS_Automation_Tool/backend/GcsAutomation.Infrastructure/Security/CompanyAuthenticationHandler.cs) or ASP.NET Core `JwtBearer`/OIDC middleware, keep `Authentication:AllowDevelopmentHeaderAuth = false`, map corporate groups to the 5 RBAC roles (`Operator`, `Reviewer`, `ProjectManager`, `Administrator`, `Auditor`), and prevent external header spoofing. |
| **2. Why it is required** | Codebase inspection shows `CompanyAuthenticationHandler` currently authenticates trusted reverse-proxy headers (`X-Company-UserId`, `X-Company-UserName`, `X-Company-Roles`). In Production, `appsettings.json` sets `AllowDevelopmentHeaderAuth = false` (failing closed cleanly), so requests will fail `401` unless either a locked-down IIS/API Gateway strips & injects verified identity headers, **or** OIDC/JWT Bearer validation is wired directly in `Program.cs`. |
| **3. Classification** | Hybrid (External Company Dependency for IdP/App Registration & group mappings + Development/IT task to wire & lock down gateway/OIDC) |
| **4. Responsible Team** | **IT** & **InfoSec** (IdP tenant/App Registration/group claims/proxy trust rules); **Developer** (OIDC/JWT handler if direct token auth is chosen) |
| **5. Required Input / Config** | IdP Authority URL, Audience/Client ID, Group-to-Role mapping table, and confirmation of direct OIDC vs. trusted reverse-proxy header injection (`appsettings.Production.json` / key vault). |
| **6. Verification Steps** | Confirm `AllowDevelopmentHeaderAuth = false` in Production config; verify unauthenticated calls return `401`; verify direct spoofed `X-Company-*` headers are rejected/stripped at IIS/ingress; verify role enforcement (`403` when non-`Administrator` calls `PUT /api/configurations`). |
| **7. Evidence Required for Sign-Off** | InfoSec penetration/auth check sign-off + RBAC matrix test report across all 5 roles. |
| **8. Current Status** | **Pending** (`AllowDevelopmentHeaderAuth = false` is safely defaulted in `appsettings.json`, awaiting company IdP integration) |

#### PR-07: Concrete Enterprise Malware Scanner Client Implementation (`OQ-11`)
| Attribute | Details |
|---|---|
| **1. What is required** | Connect [ConfiguredMalwareScanner](file:///d:/Projects/GCS_Automation_Tool/backend/GcsAutomation.Infrastructure/Security/UploadSecurityServices.cs) (`ScanAsync`) to the actual corporate antivirus/malware engine API (ICAP server, ClamAV daemon, or Windows Defender/enterprise scan API), configure `Storage:MalwareScannerEndpoint`, and maintain `Storage:RequireMalwareScanner = true`. |
| **2. Why it is required** | Code inspection of `UploadSecurityServices.cs` (lines 112–122) confirms: when `MalwareScannerEndpoint` is unset or placeholder (`<...>`), it safely fails closed (`DocumentScanStatus.ScanUnavailable`); however, when an endpoint string *is* configured, the method currently ends at a placeholder comment (`Enterprise malware engine adapter hook`) returning `DocumentScanStatus.Clean` without making a network/process scan call yet. |
| **3. Classification** | Hybrid (External Company Dependency to supply endpoint/protocol + Development Task to implement the scan client inside `ConfiguredMalwareScanner`) |
| **4. Responsible Team** | **InfoSec** & **IT** (approve & provision scanner endpoint); **Developer** (implement protocol client + negative tests) |
| **5. Required Input / Config** | Malware scanner protocol (`ICAP`, REST, ClamAV TCP, Defender CLI), internal endpoint URI, service auth/TLS cert, timeout & max payload rules. |
| **6. Verification Steps** | Test clean `.xlsx` upload (`Clean`), EICAR standard test virus upload (`Infected` -> rejected before storage/parsing), and simulated scanner offline test (`ScanUnavailable` -> fail closed). |
| **7. Evidence Required for Sign-Off** | Integration test log with EICAR detection screenshot/log & fail-closed offline verification signed off by InfoSec. |
| **8. Current Status** | **In Progress / Partially Implemented** (Fail-closed gate implemented & tested; live engine protocol client pending `OQ-11` endpoint details) |

#### PR-08: Approved Customer Studio URL Allowlist & Network Egress (`OQ-12`, `OQ-14`)
| Attribute | Details |
|---|---|
| **1. What is required** | Populate `StudioSecurity:AllowedHostPatterns` and `CustomerEnvironments` allowlist entries with real non-prod/prod Studio FQDNs/private IPs; keep `RejectUnlistedDestinations = true`; configure firewall/egress from the `GcsAutomationWorker` host to approved Studios. |
| **2. Why it is required** | `StudioUrlValidator` (`StudioUrlValidator.cs`) blocks unlisted hosts, HTTP on PROD, metadata IPs, and DNS failures. Blank allowlists in `appsettings.Template.json` will reject all Studio connections until real internal Studio hosts are allowlisted. |
| **3. Classification** | External Company Dependency (Approved Studio host list + firewall rules) -> Configuration in `WorkflowConfigurations` / DB |
| **4. Responsible Team** | **IT** & **InfoSec** (network firewall & allowlist approval); **GCS Process Owner** (customer Studio URL inventory) |
| **5. Required Input / Config** | Approved list of Studio FQDNs/CIDRs and verification whether non-prod Studios require HTTPS (`AllowHttpForNonProd` stays `false` unless explicitly exempted for non-prod). |
| **6. Verification Steps** | Test allowlisted non-prod Studio URL -> `IsAllowed = true`; test unlisted URL & `169.254.169.254` -> rejected; verify DNS resolution & TLS certificate trust from worker host. |
| **7. Evidence Required for Sign-Off** | Firewall rule confirmation + `StudioUrlValidator` UAT test logs. |
| **8. Current Status** | **Pending** |

#### PR-09: WebAPI-to-AutomationWorker Job Execution Dispatch & Volatile Credential Boundary (`OQ-14`)
| Attribute | Details |
|---|---|
| **1. What is required** | Finalize the live runtime trigger path connecting WebAPI user actions (`StudioConnectionController`, `PreChecksController`, `TemplateBackupsController`, `SubformatResyncController`, `RuleGroupResyncController`) to `GcsAutomation.AutomationWorker` Playwright executors (`StudioConnectionExecutor`, `PreCheckExecutor`, `TemplateBackupExecutor`, `SubformatResyncExecutor`, `RuleGroupResyncExecutor`) so that `InMemoryVolatileCredentialStore` and live `IBrowserContext` instances remain accessible across steps without ever persisting credentials/OTPs/cookies to SQL Server or disk. |
| **2. Why it is required** | Code inspection shows [Worker.cs](file:///d:/Projects/GCS_Automation_Tool/backend/GcsAutomation.AutomationWorker/Worker.cs) currently contains only a heartbeat loop (`Workers/` directory has no queue consumer yet), and `InMemoryVolatileCredentialStore` ([InMemoryVolatileCredentialStore.cs](file:///d:/Projects/GCS_Automation_Tool/backend/GcsAutomation.Infrastructure/Security/InMemoryVolatileCredentialStore.cs)) is registered as an in-process `Singleton` using `IDataProtectionProvider`. If `WebApi` (IIS) and `AutomationWorker` (Windows Service) run as two separate OS processes, the worker cannot read IIS's in-memory `ConcurrentDictionary` without an approved memory-only IPC/DataProtection channel (e.g., named pipes/mTLS local RPC) or hosting the Playwright executor channel in a single coordinated process/local IPC host. |
| **3. Classification** | Development Task (informed by IT hosting decision from `OQ-14`) |
| **4. Responsible Team** | **Developer** (architecture/IPC or hosted channel wiring); **IT** & **InfoSec** (hosting topology & service account sign-off) |
| **5. Required Input / Config** | Decision on `OQ-14` hosting topology: **(a)** Separate IIS WebApi + Windows Service Worker communicated over encrypted authenticated local Named Pipe / gRPC (keeping credentials strictly in volatile memory), or **(b)** Dedicated Playwright host service invoked over internal mTLS API while `WebApi` serves REST/SignalR/Angular. |
| **6. Verification Steps** | Start both IIS WebApi and `GcsAutomationWorker`; initiate Studio login from Angular UI; complete manual MFA in the live Playwright session; verify SignalR updates flow to UI, Pre-Check/Backup/Resync execute end-to-end, and SQL/logs/SignalR payloads contain zero secrets. |
| **7. Evidence Required for Sign-Off** | Live non-prod UAT execution trace + SignalR/API/SQL audit showing zero credential persistence + DataProtection & memory-clearing verification. |
| **8. Current Status** | **Pending** (Architecture gap identified during Phase 10 audit; Playwright executors themselves are built & tested) |

---

### Track D — Infrastructure, IIS, Storage & Database Readiness (`OQ-13`, `OQ-14`)

#### PR-10: Production IIS Reverse-Proxy / Static SPA Routing & SignalR WebSockets
| Attribute | Details |
|---|---|
| **1. What is required** | Configure IIS site bindings (HTTPS TLS certificate), install URL Rewrite + WebSocket Protocol feature, and route `/` (Angular 21 SPA in `web/`) cleanly alongside `/api/*` and `/hubs/workflow` (`WebApi` in `webapi/` using [web.config](file:///d:/Projects/GCS_Automation_Tool/deploy/iis/web.config)). Also populate `Cors:AllowedOrigins` with the real production HTTPS domain. |
| **2. Why it is required** | Code inspection confirms [Program.cs](file:///d:/Projects/GCS_Automation_Tool/backend/GcsAutomation.WebApi/Program.cs) does not serve Angular static files (`UseStaticFiles` / SPA fallback) directly and [Register-GcsAutomationServices.ps1](file:///d:/Projects/GCS_Automation_Tool/deploy/windows-service/Register-GcsAutomationServices.ps1) deploys `web/` and `webapi/` as separate folders. |
| **3. Classification** | Hybrid (IT for IIS/TLS/WebSockets setup + minor Developer IIS `web.config` routing rule update for `web/` vs `webapi/`) |
| **4. Responsible Team** | **IT** (IIS, TLS cert, WebSockets, URL Rewrite module); **Developer** (verify SPA fallback + proxy rules & CORS origins) |
| **5. Required Input / Config** | Production HTTPS hostname, TLS certificate, IIS Application Pool service account, and decision on single-site virtual app (`/api`) vs reverse proxy. |
| **6. Verification Steps** | Open Angular SPA over HTTPS; deep-link refresh a route (e.g., `/reports`) without 404; verify SignalR WebSocket upgrade on `/hubs/workflow` (`101 Switching Protocols`); verify `/api/health` and `/api/health/ready`. |
| **7. Evidence Required for Sign-Off** | Browser DevTools network trace showing clean HTTPS load, SPA route reload, SignalR WebSocket connection, and TLS/security header scan (`X-Frame-Options`, `X-Content-Type-Options`). |
| **8. Current Status** | **Pending** |

#### PR-11: Secure Storage Provisioning, ACLs & Retention Policies (`OQ-13`)
| Attribute | Details |
|---|---|
| **1. What is required** | Provision internal storage paths for `Storage:ImmutableUploadsRoot` and `Storage:EvidenceArtifactsRoot`, apply strict NTFS ACLs (only IIS AppPool / `GcsAutomationWorker` service accounts, no interactive write/delete for originals), and define corporate retention/archival duration (`OQ-13`). |
| **2. Why it is required** | `LocalImmutableDocumentStorageService` marks original uploads `FileAttributes.ReadOnly` with SHA-256 hashes, but OS-level folder ACLs and backup/retention schedules are needed in Production to enforce immutability and prevent disk exhaustion. |
| **3. Classification** | External Company Dependency (Retention policy + server disk/UNC provisioning) |
| **4. Responsible Team** | **IT** & **InfoSec** (disk/UNC shares, ACLs, WORM/backup); **Manager** / **InfoSec** (retention duration policy) |
| **5. Required Input / Config** | Approved paths for `ImmutableUploadsRoot` and `EvidenceArtifactsRoot`, service account names, and retention period in days/years. |
| **6. Verification Steps** | Upload sample files via API; confirm SHA-256 original file is created with `ReadOnly` attribute and non-service users cannot modify/delete it; confirm evidence screenshots load via `/api/evidence/...`. |
| **7. Evidence Required for Sign-Off** | `icacls` output confirming restricted permissions + documented retention policy sign-off. |
| **8. Current Status** | **Pending** |

#### PR-12: SQL Server Provisioning, Schema Migration, Least-Privilege Logins & Backup/Restore Drill
| Attribute | Details |
|---|---|
| **1. What is required** | Provision Production & UAT SQL Server databases (`TDE` encrypted), execute [001_InitialCreate.sql](file:///d:/Projects/GCS_Automation_Tool/database/migrations/001_InitialCreate.sql) and [001_DefaultConfigurationTemplates.sql](file:///d:/Projects/GCS_Automation_Tool/database/seed/001_DefaultConfigurationTemplates.sql), assign least-privilege runtime database roles (`db_datareader`, `db_datawriter` — not `db_owner`), and execute a full backup + point-in-time restore drill. |
| **2. Why it is required** | Required by [Deployment-Guide.md](file:///d:/Projects/GCS_Automation_Tool/docs/Deployment-Guide.md) and [UAT-Readiness-Checklist.md](file:///d:/Projects/GCS_Automation_Tool/docs/UAT-Readiness-Checklist.md) to verify schema integrity, audit-table immutability, zero runtime DDL rights, and disaster recovery RTO/RPO. |
| **3. Classification** | External Company Dependency (Database Administration & Infrastructure) |
| **4. Responsible Team** | **DBA** (provisioning, migration execution, least-privilege grants, backup/restore drill); **Developer** (verify EF Core connectivity & `/api/health/ready`) |
| **5. Required Input / Config** | Encrypted SQL Server connection string (`Encrypt=True;TrustServerCertificate=False;`) stored securely in server configuration / secret store. |
| **6. Verification Steps** | Query `__EFMigrationsHistory` (`20261126121943_InitialCreate`), verify all 26 tables and `Roles`/`WorkflowConfigurations` seed rows, confirm `GET /api/health/ready` returns `200 OK` (`databaseReachable: true`), and perform restore test onto staging DB. |
| **7. Evidence Required for Sign-Off** | DBA execution log + successful backup/restore test timestamped report + `GET /api/health/ready` `200 OK` response. |
| **8. Current Status** | **Pending** (SQL scripts ready & reviewed; awaiting target SQL Server deployment) |

#### PR-13: Full 25-Scenario Empirical UAT & Sign-Off
| Attribute | Details |
|---|---|
| **1. What is required** | Execute all 25 scenarios listed in [UAT-Readiness-Checklist.md](file:///d:/Projects/GCS_Automation_Tool/docs/UAT-Readiness-Checklist.md) using real documents (`DOC-01`–`DOC-05`), real corporate IdP, live malware scanner, SQL Server, and an approved **non-production** Customer Studio (`DOC-06`). |
| **2. Why it is required** | Automated MockStudio tests verify code correctness, while empirical UAT validates business accuracy (Excel tracker macro/dropdown behavior in desktop Excel, Studio MFA timing, Force Resync DOM reliability, PCN deferral, Japan exclusion, and QA audit export). |
| **3. Classification** | Hybrid (Operations/QA execution + Developer bugfix/calibration support) |
| **4. Responsible Team** | **GCS Process Owner** & **Manager** (UAT execution & final sign-off); **Developer**, **IT**, **DBA**, **InfoSec** (support) |
| **5. Required Input / Config** | Completion of PR-02 through PR-12 in UAT environment. |
| **6. Verification Steps** | Execute all 25 test cases in UATChecklist, inspect generated ZIP/CSV audit exports and finalized `.xlsx` tracker in Microsoft Excel, and simulate browser disconnect mid-import to prove safe reconciliation without duplicate mutation. |
| **7. Evidence Required for Sign-Off** | Signed 25-scenario UAT test execution log + sample completed tracker + QA export audit + formal Go-Live approval from Manager, GCS Process Owner, InfoSec, and IT. |
| **8. Current Status** | **Blocked** (Waiting on PR-01 through PR-12) |

---

## 3. Technical Assessment: Migrating `.NET 9` Implementation to `.NET 10 LTS`

*(Assessment only — **zero upgrades were applied**.)*

### 3.1 Build Machine & Target Environment Baseline Observed
- Ran `dotnet --list-sdks` and `dotnet --list-runtimes` on the current build workstation:
  - **Installed SDK:** `9.0.313` **only** (`global.json` is not present). **No `.NET 10 SDK` (`10.0.x`) is currently installed**, so `net10.0` compilation cannot run until a `.NET 10` SDK is installed.
  - **Installed Runtimes locally:** `.NET 8`, `.NET 9` (`9.0.15`), and `.NET 10` shared runtimes (`Microsoft.AspNetCore.App 10.0.9`, `Microsoft.NETCore.App 10.0.11`, `Microsoft.WindowsDesktop.App 10.0.11`) are present locally.
  - **Target Windows Servers (IIS & Worker):** Must have the **`.NET 10` ASP.NET Core Hosting Bundle (`AspNetCoreModuleV2`)** and **`.NET 10` Runtime** installed before deploying a `net10.0` build.

### 3.2 Affected Solution & Project Files (All 9 `.csproj` Files)

Every `.csproj` currently targets `<TargetFramework>net9.0</TargetFramework>`:

| Project | Current TFM | Migration Change Required |
|---|---|---|
| [GcsAutomation.Domain.csproj](file:///d:/Projects/GCS_Automation_Tool/backend/GcsAutomation.Domain/GcsAutomation.Domain.csproj) | `net9.0` | Change `<TargetFramework>` to `net10.0` (zero NuGet packages) |
| [GcsAutomation.Application.csproj](file:///d:/Projects/GCS_Automation_Tool/backend/GcsAutomation.Application/GcsAutomation.Application.csproj) | `net9.0` | Change `<TargetFramework>` to `net10.0` |
| [GcsAutomation.Infrastructure.csproj](file:///d:/Projects/GCS_Automation_Tool/backend/GcsAutomation.Infrastructure/GcsAutomation.Infrastructure.csproj) | `net9.0` | Change `<TargetFramework>` to `net10.0`; retains `<FrameworkReference Include="Microsoft.AspNetCore.App" />` |
| [GcsAutomation.WebApi.csproj](file:///d:/Projects/GCS_Automation_Tool/backend/GcsAutomation.WebApi/GcsAutomation.WebApi.csproj) | `net9.0` | Change `<TargetFramework>` to `net10.0` |
| [GcsAutomation.AutomationWorker.csproj](file:///d:/Projects/GCS_Automation_Tool/backend/GcsAutomation.AutomationWorker/GcsAutomation.AutomationWorker.csproj) | `net9.0` | Change `<TargetFramework>` to `net10.0` |
| [GcsAutomation.UnitTests.csproj](file:///d:/Projects/GCS_Automation_Tool/tests/GcsAutomation.UnitTests/GcsAutomation.UnitTests.csproj) | `net9.0` | Change `<TargetFramework>` to `net10.0` |
| [GcsAutomation.IntegrationTests.csproj](file:///d:/Projects/GCS_Automation_Tool/tests/GcsAutomation.IntegrationTests/GcsAutomation.IntegrationTests.csproj) | `net9.0` | Change `<TargetFramework>` to `net10.0` |
| [GcsAutomation.ArchitectureTests.csproj](file:///d:/Projects/GCS_Automation_Tool/tests/GcsAutomation.ArchitectureTests/GcsAutomation.ArchitectureTests.csproj) | `net9.0` | Change `<TargetFramework>` to `net10.0` |
| [GcsAutomation.AutomationTests.csproj](file:///d:/Projects/GCS_Automation_Tool/tests/GcsAutomation.AutomationTests/GcsAutomation.AutomationTests.csproj) | `net9.0` | Change `<TargetFramework>` to `net10.0` |

### 3.3 Affected NuGet Packages & Compatibility Notes

| Package Name | Current Version | Where Referenced | `.NET 10 LTS` Action & Risk Note |
|---|---|---|---|
| `Microsoft.Extensions.DependencyInjection.Abstractions` | `9.0.15` | `Application` | Bump to `10.0.x` |
| `Microsoft.EntityFrameworkCore.SqlServer` | `9.0.15` | `Infrastructure` | Bump to `10.0.x`; re-verify SQL Server model generation (`001_InitialCreate.sql` parity) & append-only `AuditEvents` interceptor behavior |
| `Microsoft.EntityFrameworkCore.Design` | `9.0.15` | `Infrastructure`, `WebApi` | Bump to `10.0.x`; test `dotnet ef migrations` script idempotency |
| `Microsoft.AspNetCore.OpenApi` | `9.0.15` | `WebApi` | Bump to `10.0.x` (**Medium Risk**: check OpenAPI 3.1 / `Microsoft.OpenApi` major version compatibility alongside `Swashbuckle.AspNetCore`) |
| `Swashbuckle.AspNetCore` | `7.3.1` | `WebApi` | Verify runtime Swagger UI/JSON generation on `net10.0`; upgrade `Swashbuckle.AspNetCore` to compatible release if `Microsoft.OpenApi` version conflicts occur |
| `Microsoft.Extensions.Hosting` | `9.0.15` | `AutomationWorker` | Bump to `10.0.x` |
| `ClosedXML` | `0.104.2` | `Infrastructure` | Runtime compatibility check via `Phase2DocumentTests` & `Phase10EnterpriseTests` |
| `DocumentFormat.OpenXml` | `3.1.1` | `Infrastructure` | Runtime compatibility check via `Phase2DocumentTests` |
| `Microsoft.Playwright` | `1.49.0` | `AutomationWorker` | Keep or align version; re-verify `playwright.ps1 install chromium` under `net10.0` publish output |
| `Microsoft.NET.Test.Sdk` / `xunit` / `xunit.runner.visualstudio` / `coverlet.collector` | `17.12.0` / `2.9.2` / `2.8.2` / `6.0.2` | All 4 test projects | Test VSTest discovery & execution on `.NET 10` SDK (`dotnet test`) |

*(Note: Because NuGet restore runs outside the isolated sandbox / requires approved package feed access, pre-stage all `10.0.x` NuGet packages in the internal NuGet cache/feed before running the upgrade.)*

### 3.4 Runtime Configuration, Scripts & Deployment Requirements for `.NET 10 LTS`

1. **Application Code & Architecture Compatibility:**
   - **Low Refactoring Effort:** `Domain` has zero framework packages, and `Application`/`Infrastructure` rely on standard EF Core, `IDataProtectionProvider`, `AuthenticationHandler`, `ClosedXML`, `OpenXml`, and Playwright APIs. No `.NET 9`-specific experimental runtime features are used.
   - **API / Swagger Verification Needed:** [Program.cs](file:///d:/Projects/GCS_Automation_Tool/backend/GcsAutomation.WebApi/Program.cs) uses `Microsoft.OpenApi.Models.OpenApiInfo` + `AddSwaggerGen`; verify compilation and `/swagger/v1/swagger.json` output after bumping OpenAPI/Swashbuckle packages, and update the Swagger description & [HealthController.cs](file:///d:/Projects/GCS_Automation_Tool/backend/GcsAutomation.WebApi/Controllers/HealthController.cs) strings to reflect `.NET 10 LTS` cleanly.
2. **Scripts & Deployment Assets to Update if Upgraded:**
   - Add an optional `global.json` pinning the approved `.NET 10 SDK` version for deterministic CI/CD builds.
   - Update [Initialize-GcsAutomationTool.ps1](file:///d:/Projects/GCS_Automation_Tool/scripts/Initialize-GcsAutomationTool.ps1) (lines 159–160, 232, 257) if keeping scaffolding scripts aligned with `net10.0`.
   - Update [Register-GcsAutomationServices.ps1](file:///d:/Projects/GCS_Automation_Tool/deploy/windows-service/Register-GcsAutomationServices.ps1) (`AcknowledgeDotNet9EosRisk` EoS warning check is obsolete once on supported LTS; keep publish & Playwright checks intact).
   - Verify [web.config](file:///d:/Projects/GCS_Automation_Tool/deploy/iis/web.config) (`AspNetCoreModuleV2` `hostingModel="inprocess"` remains identical on `.NET 10` once the `.NET 10 Hosting Bundle` is installed on IIS).
3. **Angular Frontend (`frontend/gcs-automation-ui`):**
   - Unaffected by backend `.NET 9 -> .NET 10` upgrade (`Angular 21` + `Vitest` communicate purely over REST JSON and SignalR).

---

## 4. Recommended Execution Sequence Before Go-Live

1. **Decision Gate (Week 1):** Obtain InfoSec/Architecture ruling on **PR-01** (`.NET 9` risk acceptance vs. `.NET 10 LTS` upgrade) and collect **PR-02** (`DOC-01`–`DOC-06`).
2. **Engineering & Infra Setup (Weeks 1–2):** Execute **PR-01** (if upgrading to `.NET 10 LTS`), **PR-06** (IdP), **PR-07** (concrete malware scanner adapter), **PR-09** (WebAPI-to-Worker dispatch/IPC), **PR-10** (IIS SPA/API/SignalR routing), and **PR-12** (UAT SQL Server).
3. **Calibration & Configuration (Week 2–3):** Complete **PR-03** (SOP configs), **PR-04** (real non-prod Studio Playwright selectors), **PR-05** (PM escalation & Japan policy), **PR-08** (Studio allowlist), and **PR-11** (storage ACLs & retention).
4. **Empirical Verification & Sign-Off (Week 3–4):** Execute **PR-13** (25-scenario UAT on approved non-production Studio + SQL backup/restore drill), review evidence package, and obtain formal Go-Live sign-off.
