namespace GcsAutomation.Domain.JapanWorkflow;

using GcsAutomation.Domain.Common;

/// <summary>
/// Enforces the mandatory isolation rule for Japan across Subformat and Rule Group workflows.
/// </summary>
public static class JapanIsolationPolicy
{
    public const string DefaultNotProcessedStatus = "NOT_PROCESSED — EXPLICIT JAPAN INSTRUCTION REQUIRED";

    public static bool CanProcessJapan(
        bool hasExplicitInstruction,
        bool hasApprovedJapanSop,
        bool hasExplicitEmployeeApproval)
    {
        return hasExplicitInstruction && hasApprovedJapanSop && hasExplicitEmployeeApproval;
    }

    public static bool CanExecuteDestructiveJapanOperation(
        bool hasApprovedJapanSop,
        bool hasVerifiedBackup,
        bool hasExplicitAuthorizedApproval,
        bool isPermittedByCompanyPolicyAndStudio)
    {
        return hasApprovedJapanSop
            && hasVerifiedBackup
            && hasExplicitAuthorizedApproval
            && isPermittedByCompanyPolicyAndStudio;
    }

    public static WorkflowStepStatus GetInitialJapanStepStatus(bool hasExplicitInstruction) =>
        hasExplicitInstruction
            ? WorkflowStepStatus.WaitingApproval
            : WorkflowStepStatus.NotProcessedExplicitInstructionRequired;
}
