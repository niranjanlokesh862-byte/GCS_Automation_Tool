# Enterprise Deployment Guide — GCS Automation Tool

> **Target Stack:** Angular 21 SPA | .NET 9 ASP.NET Core WebAPI (`IIS`) | .NET 9 AutomationWorker (`Windows Service`) | Microsoft SQL Server (EF Core 9)

---

## 1. Mandatory Production Pre-Requisite (.NET 9 EoS Sign-Off)

- `.NET 9` (Standard Term Support) has reached **End of Support**.
- Formal written **InfoSec & Architecture Risk Acceptance** is required before deploying `.NET 9` into production (or an approved upgrade schedule to a supported LTS runtime).
- Health check endpoint `GET /api/health/ready` explicitly surfaces `"runtimeEosRiskAcknowledged": false` until enterprise sign-off governance is recorded.

---

## 2. Database Provisioning & Migration (SQL Server)

1. Provision a dedicated SQL Server database (`GCSAutomationTool`) with Transparent Data Encryption (TDE) and least-privilege service logins (`db_datareader`, `db_datawriter` — no `db_owner` for runtime accounts).
2. Review and execute the DBA-approved schema migration script:
   - [001_InitialCreate.sql](file:///d:/Projects/GCS_Automation_Tool/database/migrations/001_InitialCreate.sql)
3. Execute the idempotent lookup & policy template seed script (zero customer PII, URLs, or passwords):
   - [001_DefaultConfigurationTemplates.sql](file:///d:/Projects/GCS_Automation_Tool/database/seed/001_DefaultConfigurationTemplates.sql)
4. Enable scheduled SQL Server full + transaction log backups and test point-in-time restore onto a non-prod SQL instance before go-live.

---

## 3. Configuration & Security Hardening

Use [appsettings.Template.json](file:///d:/Projects/GCS_Automation_Tool/backend/GcsAutomation.WebApi/Configuration/appsettings.Template.json) to prepare `appsettings.Production.json` (stored outside source control):

- **Authentication:** `AllowDevelopmentHeaderAuth` MUST remain `false`; integrate company OIDC / trusted identity gateway headers.
- **Malware Scanning:** Configure `Storage:MalwareScannerEndpoint` and keep `Storage:RequireMalwareScanner = true` in Production so unscannable uploads fail closed.
- **Studio URL Security:** Keep `RejectUnlistedDestinations = true` and populate customer environment allowlists via Administration UI or `WorkflowConfigurations`.
- **Storage Isolation:** Store immutable uploads and masked evidence on restricted internal UNC/local paths accessible only to IIS AppPool and `GcsAutomationWorker` service accounts.
- **Zero Secrets Check:** Confirm zero passwords, OTPs, cookies, or Studio credentials exist in configuration files or database tables.

---

## 4. Windows Server, IIS & Worker Service Deployment

Run the idempotent deployment script from an elevated PowerShell session:
- [Register-GcsAutomationServices.ps1](file:///d:/Projects/GCS_Automation_Tool/deploy/windows-service/Register-GcsAutomationServices.ps1)

Key deployment targets provisioned:
1. **IIS WebAPI Site:** Uses [web.config](file:///d:/Projects/GCS_Automation_Tool/deploy/iis/web.config) (`AspNetCoreModuleV2`, in-process hosting, `50 MB` request limit, strict security headers).
2. **Angular 21 SPA (`web/`):** Served over HTTPS with API & SignalR WebSocket proxy routing to `/api` and `/hubs/workflow`.
3. **Playwright Automation Worker Windows Service (`GcsAutomationWorker`):**
   - Configured with `PLAYWRIGHT_BROWSERS_PATH` pointing to shared Chromium installation (`playwright.ps1 install chromium`).
   - Enforces `EnvironmentLockCoordinator` (1 active job per environment default).
4. Verify post-deploy readiness:
   - `GET https://<host>/api/health` -> `200 OK`
   - `GET https://<host>/api/health/ready` -> `200 OK` (`databaseReachable: true`)
