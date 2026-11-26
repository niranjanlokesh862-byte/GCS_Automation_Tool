-- Idempotent Default Configuration Templates (No Customer PII, Studio URLs, or Secrets)
-- Matches 001_InitialCreate.sql schema exactly for SQL Server / EF Core 9

SET NOCOUNT ON;

-- 1. Standard RBAC Roles
MERGE INTO [dbo].[Roles] AS Target
USING (VALUES
    (NEWID(), N'Operator', N'Creates update jobs, uploads documents, enters volatile credentials, monitors jobs'),
    (NEWID(), N'Reviewer', N'Reviews Pre-Check discrepancies, Force Resync checkpoints, and PCN/Region approvals'),
    (NEWID(), N'ProjectManager', N'Handles Managed Services handoffs and Customer Classification escalations'),
    (NEWID(), N'Administrator', N'Manages WorkflowConfigurations, URL allowlists, selector profiles, and Japan policy gates'),
    (NEWID(), N'Auditor', N'Read-only access to reports, masked evidence, finalized trackers, and append-only AuditEvents')
) AS Source ([Id], [Name], [Description])
ON Target.[Name] = Source.[Name]
WHEN NOT MATCHED THEN
    INSERT ([Id], [Name], [Description], [CreatedAtUtc], [CreatedBy])
    VALUES (Source.[Id], Source.[Name], Source.[Description], SYSUTCDATETIME(), N'seed-template');

-- 2. Default WorkflowConfigurations (Non-Secret Operational Policies & Category Mappings)
MERGE INTO [dbo].[WorkflowConfigurations] AS Target
USING (VALUES
    (NEWID(), N'SubformatPolicy', N'StandardItemOrderJson', N'["Supplement","Reference","Labels","ReservedData"]', N'Default Subformat processing sequence per non-Japan region'),
    (NEWID(), N'SubformatPolicy', N'DeferPcnUntilAfterRuleGroup', N'true', N'Defer PCN Subformat execution until Rule Group resync completes'),
    (NEWID(), N'JapanPolicy', N'DefaultJapanStatus', N'"NOT_PROCESSED — EXPLICIT JAPAN INSTRUCTION REQUIRED"', N'Isolated default state for Japan rows'),
    (NEWID(), N'JapanPolicy', N'RequireAllFourDestructiveGates', N'true', N'Blocks destructive Japan SQL unless SOP, Backup, Approval, and Policy are verified'),
    (NEWID(), N'CategoryMapping', N'ExcludedFromStandardRegionsJson', N'["Global","Transportation","PCN","Japan"]', N'Entries excluded from standard regional counts and standard loops'),
    (NEWID(), N'ApprovalPolicy', N'AllowAutoForceResync', N'false', N'Never auto-approve Force Resync on No Change'),
    (NEWID(), N'ConcurrencyPolicy', N'MaxActiveJobsPerEnvironment', N'1', N'Single-active-job-per-environment lock default')
) AS Source ([Id], [Category], [ConfigKey], [ConfigValueJson], [Description])
ON Target.[Category] = Source.[Category] AND Target.[ConfigKey] = Source.[ConfigKey]
WHEN NOT MATCHED THEN
    INSERT ([Id], [Category], [ConfigKey], [ConfigValueJson], [Description], [IsActive], [CreatedAtUtc], [CreatedBy])
    VALUES (Source.[Id], Source.[Category], Source.[ConfigKey], Source.[ConfigValueJson], Source.[Description], 1, SYSUTCDATETIME(), N'seed-template');
GO
