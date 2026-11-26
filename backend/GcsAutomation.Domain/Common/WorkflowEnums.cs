namespace GcsAutomation.Domain.Common;

public enum EnvironmentType
{
    Production = 1,
    NonProduction = 2
}

public enum CustomerClassification
{
    Unknown = 0,
    ELite = 1,
    ManagedServices = 2,
    Other = 3
}

public enum JobStatus
{
    Draft = 0,
    DocumentsUploaded = 1,
    TicketAnalyzed = 2,
    PausedClassificationReview = 3,
    PausedTicketConflict = 4,
    RoutedToPmTeam = 5,
    ReadyForStudioConnection = 6,
    PausedForMfa = 7,
    PreCheckRunning = 8,
    PausedPreCheckApproval = 9,
    PausedRegionMismatch = 10,
    BackupRunning = 11,
    PausedBackupConfirmation = 12,
    SubformatResyncRunning = 13,
    PausedForceResyncApproval = 14,
    PausedItemConfirmation = 15,
    PausedRegionApproval = 16,
    RuleGroupResyncRunning = 17,
    JapanReviewRequired = 18,
    FinalApprovalPending = 19,
    Completed = 20,
    Blocked = 21,
    Failed = 22,
    Cancelled = 23
}

public enum CheckStatus
{
    Match = 1,
    Mismatch = 2,
    NotVerified = 3,
    PendingReview = 4,
    NotApplicable = 5,
    Blocked = 6
}

public enum RegionCategory
{
    Geographical = 1,
    Global = 2,
    Transportation = 3,
    Pcn = 4,
    Japan = 5,
    Unclassified = 6
}

public enum SubformatItemType
{
    Supplement = 1,
    Reference = 2,
    Labels = 3,
    ReservedData = 4,
    PcnSubformat = 5,
    JapanSubformat = 6
}

public enum RuleGroupCategory
{
    Regional = 1,
    TransportationWizard = 2,
    GlobalWizard = 3,
    PcnRelated = 4,
    JapanReserved = 5,
    Unclassified = 6
}

public enum WorkflowStepType
{
    TicketAnalysis = 1,
    ClassificationGate = 2,
    StudioConnection = 3,
    PreCheck = 4,
    OldAuthoringTemplateBackup = 5,
    SubformatResync = 6,
    RuleGroupResync = 7,
    PcnDeferredResync = 8,
    JapanWorkflow = 9,
    FinalVerification = 10
}

public enum WorkflowStepStatus
{
    Pending = 0,
    InProgress = 1,
    WaitingApproval = 2,
    Completed = 3,
    Skipped = 4,
    Deferred = 5,
    Blocked = 6,
    Failed = 7,
    NotProcessedExplicitInstructionRequired = 8
}

public enum ApprovalType
{
    CustomerClassification = 1,
    ExtractedTicketData = 2,
    RegionCountMismatch = 3,
    PreCheckCompletion = 4,
    BackupCompletion = 5,
    ForceResync = 6,
    ItemCompletionContinuation = 7,
    RegionCompletionContinuation = 8,
    JapanSpecificInstruction = 9,
    FinalJobCompletion = 10
}

public enum ApprovalDecision
{
    Pending = 0,
    Approved = 1,
    Declined = 2,
    Paused = 3
}

public enum DocumentScanStatus
{
    Pending = 0,
    Clean = 1,
    Quarantined = 2,
    ScanUnavailable = 3
}

public enum StudioSessionState
{
    Initialized = 0,
    AwaitingMfa = 1,
    Authenticated = 2,
    Disconnected = 3,
    Closed = 4,
    Failed = 5
}
