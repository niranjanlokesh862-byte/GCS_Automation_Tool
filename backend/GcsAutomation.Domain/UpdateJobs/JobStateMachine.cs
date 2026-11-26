namespace GcsAutomation.Domain.UpdateJobs;

using GcsAutomation.Domain.Common;

/// <summary>
/// Enforces durable workflow state transitions and mandatory safety invariants.
/// </summary>
public static class JobStateMachine
{
    private static readonly IReadOnlyDictionary<JobStatus, JobStatus[]> AllowedTransitions =
        new Dictionary<JobStatus, JobStatus[]>
        {
            [JobStatus.Draft] = [JobStatus.DocumentsUploaded, JobStatus.Cancelled],
            [JobStatus.DocumentsUploaded] = [JobStatus.TicketAnalyzed, JobStatus.PausedTicketConflict, JobStatus.Cancelled, JobStatus.Failed],
            [JobStatus.PausedTicketConflict] = [JobStatus.TicketAnalyzed, JobStatus.Cancelled, JobStatus.Failed],
            [JobStatus.TicketAnalyzed] = [JobStatus.PausedClassificationReview, JobStatus.RoutedToPmTeam, JobStatus.ReadyForStudioConnection, JobStatus.Cancelled],
            [JobStatus.PausedClassificationReview] = [JobStatus.RoutedToPmTeam, JobStatus.ReadyForStudioConnection, JobStatus.Blocked, JobStatus.Cancelled],
            [JobStatus.RoutedToPmTeam] = [JobStatus.ReadyForStudioConnection, JobStatus.Blocked, JobStatus.Cancelled],
            [JobStatus.ReadyForStudioConnection] = [JobStatus.PausedForMfa, JobStatus.PreCheckRunning, JobStatus.Blocked, JobStatus.Failed, JobStatus.Cancelled],
            [JobStatus.PausedForMfa] = [JobStatus.PreCheckRunning, JobStatus.Blocked, JobStatus.Failed, JobStatus.Cancelled],
            [JobStatus.PreCheckRunning] = [JobStatus.PausedPreCheckApproval, JobStatus.PausedRegionMismatch, JobStatus.Blocked, JobStatus.Failed],
            [JobStatus.PausedRegionMismatch] = [JobStatus.PausedPreCheckApproval, JobStatus.Blocked, JobStatus.Cancelled],
            [JobStatus.PausedPreCheckApproval] = [JobStatus.BackupRunning, JobStatus.Blocked, JobStatus.Cancelled],
            [JobStatus.BackupRunning] = [JobStatus.PausedBackupConfirmation, JobStatus.Blocked, JobStatus.Failed],
            [JobStatus.PausedBackupConfirmation] = [JobStatus.SubformatResyncRunning, JobStatus.Blocked, JobStatus.Cancelled],
            [JobStatus.SubformatResyncRunning] = [JobStatus.PausedForceResyncApproval, JobStatus.PausedItemConfirmation, JobStatus.PausedRegionApproval, JobStatus.RuleGroupResyncRunning, JobStatus.Blocked, JobStatus.Failed],
            [JobStatus.PausedForceResyncApproval] = [JobStatus.SubformatResyncRunning, JobStatus.RuleGroupResyncRunning, JobStatus.Blocked, JobStatus.Cancelled],
            [JobStatus.PausedItemConfirmation] = [JobStatus.SubformatResyncRunning, JobStatus.PausedRegionApproval, JobStatus.Blocked, JobStatus.Cancelled],
            [JobStatus.PausedRegionApproval] = [JobStatus.SubformatResyncRunning, JobStatus.RuleGroupResyncRunning, JobStatus.JapanReviewRequired, JobStatus.FinalApprovalPending, JobStatus.Blocked, JobStatus.Cancelled],
            [JobStatus.RuleGroupResyncRunning] = [JobStatus.PausedForceResyncApproval, JobStatus.PausedRegionApproval, JobStatus.JapanReviewRequired, JobStatus.FinalApprovalPending, JobStatus.Blocked, JobStatus.Failed],
            [JobStatus.JapanReviewRequired] = [JobStatus.FinalApprovalPending, JobStatus.Blocked, JobStatus.Cancelled],
            [JobStatus.FinalApprovalPending] = [JobStatus.Completed, JobStatus.Blocked, JobStatus.Cancelled],
            [JobStatus.Blocked] = [JobStatus.ReadyForStudioConnection, JobStatus.PreCheckRunning, JobStatus.BackupRunning, JobStatus.SubformatResyncRunning, JobStatus.RuleGroupResyncRunning, JobStatus.Cancelled],
            [JobStatus.Failed] = [JobStatus.ReadyForStudioConnection, JobStatus.PreCheckRunning, JobStatus.Blocked, JobStatus.Cancelled],
            [JobStatus.Completed] = [],
            [JobStatus.Cancelled] = []
        };

    public static bool CanTransition(JobStatus from, JobStatus to) =>
        AllowedTransitions.TryGetValue(from, out var allowed) && allowed.Contains(to);

    public static void EnsureCanTransition(JobStatus from, JobStatus to)
    {
        if (!CanTransition(from, to))
        {
            throw new InvalidOperationException($"Invalid workflow state transition from {from} to {to}.");
        }
    }

    public static JobStatus ResolveClassificationGateTarget(CustomerClassification classification, bool isEmployeeVerified)
    {
        return classification switch
        {
            CustomerClassification.ELite when isEmployeeVerified => JobStatus.ReadyForStudioConnection,
            CustomerClassification.ELite => JobStatus.PausedClassificationReview,
            CustomerClassification.ManagedServices => JobStatus.RoutedToPmTeam,
            _ => JobStatus.PausedClassificationReview
        };
    }
}
