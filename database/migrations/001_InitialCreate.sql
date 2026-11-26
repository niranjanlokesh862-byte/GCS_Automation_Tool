IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [AuditEvents] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NULL,
        [CorrelationId] nvarchar(100) NOT NULL,
        [EventType] nvarchar(150) NOT NULL,
        [ActorIdentity] nvarchar(200) NOT NULL,
        [EntityName] nvarchar(150) NOT NULL,
        [EntityId] nvarchar(100) NULL,
        [Summary] nvarchar(2000) NOT NULL,
        [MetadataJson] nvarchar(max) NULL,
        [OccurredAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_AuditEvents] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [Customers] (
        [Id] uniqueidentifier NOT NULL,
        [CustomerCode] nvarchar(100) NOT NULL,
        [Name] nvarchar(250) NOT NULL,
        [DefaultClassification] nvarchar(50) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Customers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [Roles] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] uniqueidentifier NOT NULL,
        [ExternalIdentityId] nvarchar(200) NOT NULL,
        [UserName] nvarchar(200) NOT NULL,
        [DisplayName] nvarchar(200) NOT NULL,
        [Email] nvarchar(320) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [WorkflowConfigurations] (
        [Id] uniqueidentifier NOT NULL,
        [Category] nvarchar(100) NOT NULL,
        [ConfigKey] nvarchar(150) NOT NULL,
        [ConfigValueJson] nvarchar(max) NOT NULL,
        [Description] nvarchar(500) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_WorkflowConfigurations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [CustomerEnvironments] (
        [Id] uniqueidentifier NOT NULL,
        [CustomerId] uniqueidentifier NOT NULL,
        [EnvironmentName] nvarchar(150) NOT NULL,
        [EnvironmentType] nvarchar(40) NOT NULL,
        [StudioBaseUrl] nvarchar(500) NOT NULL,
        [IsAllowlisted] bit NOT NULL,
        [AllowConcurrentJobs] bit NOT NULL,
        [ExpectedStudioVersion] nvarchar(100) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_CustomerEnvironments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CustomerEnvironments_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [UserRoles] (
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_UserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_UserRoles_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_UserRoles_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [UpdateJobs] (
        [Id] uniqueidentifier NOT NULL,
        [JobReferenceNumber] nvarchar(64) NOT NULL,
        [CustomerId] uniqueidentifier NOT NULL,
        [CustomerEnvironmentId] uniqueidentifier NOT NULL,
        [AssignedEmployeeId] uniqueidentifier NOT NULL,
        [EnvironmentType] nvarchar(40) NOT NULL,
        [CustomerClassification] nvarchar(50) NOT NULL,
        [TicketNumber] nvarchar(100) NOT NULL,
        [RequestedQuarter] nvarchar(50) NOT NULL,
        [StudioUrl] nvarchar(500) NOT NULL,
        [ExpectedRegionCount] int NULL,
        [Status] nvarchar(60) NOT NULL,
        [StatusReason] nvarchar(1000) NULL,
        [CompletedAtUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_UpdateJobs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UpdateJobs_CustomerEnvironments_CustomerEnvironmentId] FOREIGN KEY ([CustomerEnvironmentId]) REFERENCES [CustomerEnvironments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_UpdateJobs_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_UpdateJobs_Users_AssignedEmployeeId] FOREIGN KEY ([AssignedEmployeeId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [ChemAdvisorChecks] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [DetectedQuarterRelease] nvarchar(100) NULL,
        [TicketTargetQuarter] nvarchar(100) NULL,
        [Status] nvarchar(40) NOT NULL,
        [Details] nvarchar(max) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ChemAdvisorChecks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ChemAdvisorChecks_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [EvidenceFiles] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [EvidenceType] nvarchar(100) NOT NULL,
        [RegionCode] nvarchar(100) NULL,
        [RelatedRecordName] nvarchar(300) NULL,
        [FileName] nvarchar(260) NOT NULL,
        [StoredRelativePath] nvarchar(500) NOT NULL,
        [ContentType] nvarchar(150) NOT NULL,
        [FileSizeBytes] bigint NOT NULL,
        [Sha256Hash] nvarchar(64) NOT NULL,
        [IsSecretMasked] bit NOT NULL,
        [CapturedAtUtc] datetimeoffset NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_EvidenceFiles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_EvidenceFiles_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [PreCheckResults] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [CheckCategory] nvarchar(100) NOT NULL,
        [CheckName] nvarchar(200) NOT NULL,
        [ExpectedValue] nvarchar(500) NULL,
        [DetectedValue] nvarchar(500) NULL,
        [Status] nvarchar(40) NOT NULL,
        [RequiresEmployeeAction] bit NOT NULL,
        [Remarks] nvarchar(max) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PreCheckResults] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PreCheckResults_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [RegionDiscoveries] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [SourceScreen] nvarchar(100) NOT NULL,
        [RegionCodeOrName] nvarchar(200) NOT NULL,
        [Category] nvarchar(40) NOT NULL,
        [IsJapan] bit NOT NULL,
        [IsIncludedInStandardResync] bit NOT NULL,
        [IsConfirmedByEmployee] bit NOT NULL,
        [Notes] nvarchar(max) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_RegionDiscoveries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RegionDiscoveries_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [RegionInstructionDocuments] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [OriginalFileName] nvarchar(260) NOT NULL,
        [StoredRelativePath] nvarchar(500) NOT NULL,
        [FileSizeBytes] bigint NOT NULL,
        [Sha256Hash] nvarchar(64) NOT NULL,
        [ScanStatus] nvarchar(40) NOT NULL,
        [ParsedInstructionsJson] nvarchar(max) NOT NULL,
        [IsImmutable] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_RegionInstructionDocuments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RegionInstructionDocuments_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [StudioSessions] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [CustomerEnvironmentId] uniqueidentifier NOT NULL,
        [TargetStudioUrl] nvarchar(500) NOT NULL,
        [SessionState] nvarchar(40) NOT NULL,
        [MfaRequired] bit NOT NULL,
        [MfaPromptedAtUtc] datetimeoffset NULL,
        [MfaCompletedAtUtc] datetimeoffset NULL,
        [StartedAtUtc] datetimeoffset NOT NULL,
        [EndedAtUtc] datetimeoffset NULL,
        [TerminationReason] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_StudioSessions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StudioSessions_CustomerEnvironments_CustomerEnvironmentId] FOREIGN KEY ([CustomerEnvironmentId]) REFERENCES [CustomerEnvironments] ([Id]),
        CONSTRAINT [FK_StudioSessions_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [StudioVersionChecks] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [DetectedVersion] nvarchar(100) NULL,
        [DetectedPatch] nvarchar(100) NULL,
        [ExpectedVersion] nvarchar(100) NULL,
        [Status] nvarchar(40) NOT NULL,
        [Details] nvarchar(max) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_StudioVersionChecks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StudioVersionChecks_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [TicketDocuments] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [OriginalFileName] nvarchar(260) NOT NULL,
        [StoredRelativePath] nvarchar(500) NOT NULL,
        [ContentType] nvarchar(150) NOT NULL,
        [FileExtension] nvarchar(20) NOT NULL,
        [FileSizeBytes] bigint NOT NULL,
        [Sha256Hash] nvarchar(64) NOT NULL,
        [ScanStatus] nvarchar(40) NOT NULL,
        [IsImmutable] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_TicketDocuments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TicketDocuments_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [TrackerDocuments] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [OriginalFileName] nvarchar(260) NOT NULL,
        [OriginalStoredPath] nvarchar(500) NOT NULL,
        [WorkingCopyPath] nvarchar(500) NULL,
        [CompletedCopyPath] nvarchar(500) NULL,
        [FileSizeBytes] bigint NOT NULL,
        [OriginalSha256Hash] nvarchar(64) NOT NULL,
        [ScanStatus] nvarchar(40) NOT NULL,
        [DiscoveredSchemaJson] nvarchar(max) NOT NULL,
        [IsOriginalImmutable] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_TrackerDocuments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TrackerDocuments_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [WorkflowSteps] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [StepType] nvarchar(60) NOT NULL,
        [StepName] nvarchar(200) NOT NULL,
        [SequenceOrder] int NOT NULL,
        [RegionCode] nvarchar(100) NULL,
        [Status] nvarchar(60) NOT NULL,
        [StartedAtUtc] datetimeoffset NULL,
        [CompletedAtUtc] datetimeoffset NULL,
        [Notes] nvarchar(max) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_WorkflowSteps] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WorkflowSteps_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [BackupRecords] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [RegionCode] nvarchar(100) NOT NULL,
        [BackupCode] nvarchar(100) NOT NULL,
        [BackupDescription] nvarchar(250) NOT NULL,
        [SourceTemplateName] nvarchar(200) NOT NULL,
        [IsVerifiedInStudio] bit NOT NULL,
        [CompletionResult] nvarchar(100) NOT NULL,
        [BackedUpAtUtc] datetimeoffset NULL,
        [EvidenceFileId] uniqueidentifier NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_BackupRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BackupRecords_EvidenceFiles_EvidenceFileId] FOREIGN KEY ([EvidenceFileId]) REFERENCES [EvidenceFiles] ([Id]),
        CONSTRAINT [FK_BackupRecords_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [RuleGroupRecords] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [RegionOrCategoryName] nvarchar(150) NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [RuleGroupName] nvarchar(300) NOT NULL,
        [ExecutionOrder] int NOT NULL,
        [InitialAction] nvarchar(max) NULL,
        [ActionAfterForceResync] nvarchar(max) NULL,
        [ImportStatus] nvarchar(max) NULL,
        [FinalAction] nvarchar(max) NULL,
        [IsJapanExcluded] bit NOT NULL,
        [StepStatus] nvarchar(60) NOT NULL,
        [EvidenceFileId] uniqueidentifier NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_RuleGroupRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RuleGroupRecords_EvidenceFiles_EvidenceFileId] FOREIGN KEY ([EvidenceFileId]) REFERENCES [EvidenceFiles] ([Id]),
        CONSTRAINT [FK_RuleGroupRecords_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [SubformatRecords] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [RegionCode] nvarchar(100) NOT NULL,
        [ItemType] nvarchar(40) NOT NULL,
        [ItemDescription] nvarchar(300) NOT NULL,
        [ExecutionOrder] int NOT NULL,
        [InitialAction] nvarchar(max) NULL,
        [ActionAfterForceResync] nvarchar(max) NULL,
        [ImportStatus] nvarchar(max) NULL,
        [FinalAction] nvarchar(max) NULL,
        [IsPresentInStudio] bit NOT NULL,
        [IsDeferredForRuleGroup] bit NOT NULL,
        [IsJapanExcluded] bit NOT NULL,
        [StepStatus] nvarchar(60) NOT NULL,
        [EvidenceFileId] uniqueidentifier NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SubformatRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SubformatRecords_EvidenceFiles_EvidenceFileId] FOREIGN KEY ([EvidenceFileId]) REFERENCES [EvidenceFiles] ([Id]),
        CONSTRAINT [FK_SubformatRecords_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [ExtractedTicketFields] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [SourceTicketDocumentId] uniqueidentifier NULL,
        [FieldName] nvarchar(150) NOT NULL,
        [ExtractedValue] nvarchar(2000) NULL,
        [ConfirmedValue] nvarchar(2000) NULL,
        [SourceEvidenceSnippet] nvarchar(max) NULL,
        [SourcePageOrLocation] nvarchar(200) NULL,
        [HasConflict] bit NOT NULL,
        [RequiresReview] bit NOT NULL,
        [IsConfirmed] bit NOT NULL,
        [ConfirmedBy] nvarchar(200) NULL,
        [ConfirmedAtUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ExtractedTicketFields] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ExtractedTicketFields_TicketDocuments_SourceTicketDocumentId] FOREIGN KEY ([SourceTicketDocumentId]) REFERENCES [TicketDocuments] ([Id]),
        CONSTRAINT [FK_ExtractedTicketFields_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [TrackerUpdates] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [TrackerDocumentId] uniqueidentifier NOT NULL,
        [WorksheetName] nvarchar(150) NOT NULL,
        [CellAddress] nvarchar(32) NOT NULL,
        [PreviousValue] nvarchar(1000) NULL,
        [NewValue] nvarchar(1000) NOT NULL,
        [WorkflowStep] nvarchar(60) NOT NULL,
        [RegionCode] nvarchar(100) NULL,
        [AppliedAtUtc] datetimeoffset NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_TrackerUpdates] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TrackerUpdates_TrackerDocuments_TrackerDocumentId] FOREIGN KEY ([TrackerDocumentId]) REFERENCES [TrackerDocuments] ([Id]),
        CONSTRAINT [FK_TrackerUpdates_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [ExecutionAttempts] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [WorkflowStepId] uniqueidentifier NOT NULL,
        [IdempotencyKey] nvarchar(200) NOT NULL,
        [AttemptNumber] int NOT NULL,
        [OperationName] nvarchar(150) NOT NULL,
        [TargetRecordKey] nvarchar(300) NOT NULL,
        [Status] nvarchar(60) NOT NULL,
        [RequiresReconciliation] bit NOT NULL,
        [ErrorDetails] nvarchar(max) NULL,
        [StartedAtUtc] datetimeoffset NOT NULL,
        [FinishedAtUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ExecutionAttempts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ExecutionAttempts_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ExecutionAttempts_WorkflowSteps_WorkflowStepId] FOREIGN KEY ([WorkflowStepId]) REFERENCES [WorkflowSteps] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [WorkflowApprovals] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [WorkflowStepId] uniqueidentifier NULL,
        [ApprovalType] nvarchar(60) NOT NULL,
        [PromptTitle] nvarchar(250) NOT NULL,
        [PromptMessage] nvarchar(2000) NOT NULL,
        [RequestedBy] nvarchar(200) NOT NULL,
        [RequestedAtUtc] datetimeoffset NOT NULL,
        [Decision] nvarchar(30) NOT NULL,
        [DecidedBy] nvarchar(200) NULL,
        [DecidedAtUtc] datetimeoffset NULL,
        [EmployeeRemarks] nvarchar(max) NULL,
        [RelatedStudioRecord] nvarchar(300) NULL,
        [EvidenceFileId] uniqueidentifier NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_WorkflowApprovals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WorkflowApprovals_EvidenceFiles_EvidenceFileId] FOREIGN KEY ([EvidenceFileId]) REFERENCES [EvidenceFiles] ([Id]),
        CONSTRAINT [FK_WorkflowApprovals_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_WorkflowApprovals_WorkflowSteps_WorkflowStepId] FOREIGN KEY ([WorkflowStepId]) REFERENCES [WorkflowSteps] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE TABLE [ForceResyncApprovals] (
        [Id] uniqueidentifier NOT NULL,
        [UpdateJobId] uniqueidentifier NOT NULL,
        [WorkflowApprovalId] uniqueidentifier NOT NULL,
        [ModuleName] nvarchar(100) NOT NULL,
        [RegionCode] nvarchar(100) NOT NULL,
        [RecordName] nvarchar(300) NOT NULL,
        [ObservedActionBefore] nvarchar(100) NOT NULL,
        [Decision] nvarchar(30) NOT NULL,
        [ObservedActionAfter] nvarchar(100) NULL,
        [ExecutedAtUtc] datetimeoffset NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [CreatedBy] nvarchar(200) NOT NULL,
        [ModifiedAtUtc] datetimeoffset NULL,
        [ModifiedBy] nvarchar(200) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ForceResyncApprovals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ForceResyncApprovals_UpdateJobs_UpdateJobId] FOREIGN KEY ([UpdateJobId]) REFERENCES [UpdateJobs] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ForceResyncApprovals_WorkflowApprovals_WorkflowApprovalId] FOREIGN KEY ([WorkflowApprovalId]) REFERENCES [WorkflowApprovals] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditEvents_UpdateJobId_OccurredAtUtc] ON [AuditEvents] ([UpdateJobId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_BackupRecords_EvidenceFileId] ON [BackupRecords] ([EvidenceFileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_BackupRecords_UpdateJobId_RegionCode_BackupCode] ON [BackupRecords] ([UpdateJobId], [RegionCode], [BackupCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ChemAdvisorChecks_UpdateJobId] ON [ChemAdvisorChecks] ([UpdateJobId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CustomerEnvironments_CustomerId_EnvironmentName] ON [CustomerEnvironments] ([CustomerId], [EnvironmentName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Customers_CustomerCode] ON [Customers] ([CustomerCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_EvidenceFiles_UpdateJobId] ON [EvidenceFiles] ([UpdateJobId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ExecutionAttempts_IdempotencyKey] ON [ExecutionAttempts] ([IdempotencyKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ExecutionAttempts_UpdateJobId] ON [ExecutionAttempts] ([UpdateJobId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ExecutionAttempts_WorkflowStepId] ON [ExecutionAttempts] ([WorkflowStepId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ExtractedTicketFields_SourceTicketDocumentId] ON [ExtractedTicketFields] ([SourceTicketDocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ExtractedTicketFields_UpdateJobId_FieldName] ON [ExtractedTicketFields] ([UpdateJobId], [FieldName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ForceResyncApprovals_UpdateJobId] ON [ForceResyncApprovals] ([UpdateJobId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ForceResyncApprovals_WorkflowApprovalId] ON [ForceResyncApprovals] ([WorkflowApprovalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PreCheckResults_UpdateJobId] ON [PreCheckResults] ([UpdateJobId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RegionDiscoveries_UpdateJobId_SourceScreen_RegionCodeOrName] ON [RegionDiscoveries] ([UpdateJobId], [SourceScreen], [RegionCodeOrName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RegionInstructionDocuments_UpdateJobId] ON [RegionInstructionDocuments] ([UpdateJobId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Roles_Name] ON [Roles] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RuleGroupRecords_EvidenceFileId] ON [RuleGroupRecords] ([EvidenceFileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RuleGroupRecords_UpdateJobId_RegionOrCategoryName_ExecutionOrder] ON [RuleGroupRecords] ([UpdateJobId], [RegionOrCategoryName], [ExecutionOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StudioSessions_CustomerEnvironmentId] ON [StudioSessions] ([CustomerEnvironmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StudioSessions_UpdateJobId] ON [StudioSessions] ([UpdateJobId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StudioVersionChecks_UpdateJobId] ON [StudioVersionChecks] ([UpdateJobId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SubformatRecords_EvidenceFileId] ON [SubformatRecords] ([EvidenceFileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SubformatRecords_UpdateJobId_RegionCode_ExecutionOrder] ON [SubformatRecords] ([UpdateJobId], [RegionCode], [ExecutionOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TicketDocuments_UpdateJobId] ON [TicketDocuments] ([UpdateJobId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TrackerDocuments_UpdateJobId] ON [TrackerDocuments] ([UpdateJobId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TrackerUpdates_TrackerDocumentId] ON [TrackerUpdates] ([TrackerDocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TrackerUpdates_UpdateJobId] ON [TrackerUpdates] ([UpdateJobId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UpdateJobs_AssignedEmployeeId] ON [UpdateJobs] ([AssignedEmployeeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UpdateJobs_CustomerEnvironmentId_Status] ON [UpdateJobs] ([CustomerEnvironmentId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UpdateJobs_CustomerId] ON [UpdateJobs] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_UpdateJobs_JobReferenceNumber] ON [UpdateJobs] ([JobReferenceNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UserRoles_RoleId] ON [UserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_ExternalIdentityId] ON [Users] ([ExternalIdentityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Users_UserName] ON [Users] ([UserName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_WorkflowApprovals_EvidenceFileId] ON [WorkflowApprovals] ([EvidenceFileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_WorkflowApprovals_UpdateJobId_Decision] ON [WorkflowApprovals] ([UpdateJobId], [Decision]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_WorkflowApprovals_WorkflowStepId] ON [WorkflowApprovals] ([WorkflowStepId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_WorkflowConfigurations_Category_ConfigKey] ON [WorkflowConfigurations] ([Category], [ConfigKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_WorkflowSteps_UpdateJobId_SequenceOrder] ON [WorkflowSteps] ([UpdateJobId], [SequenceOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126121943_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261126121943_InitialCreate', N'9.0.15');
END;

COMMIT;
GO

