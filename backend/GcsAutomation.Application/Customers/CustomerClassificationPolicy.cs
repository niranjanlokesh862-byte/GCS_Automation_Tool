namespace GcsAutomation.Application.Customers;

using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.UpdateJobs;

public sealed record ClassificationRoutingOutcome(
    CustomerClassification Classification,
    JobStatus ResultingStatus,
    bool RequiresPmTeamRouting,
    bool CanProceedToStudioConnection,
    string GuidanceMessage);

/// <summary>
/// Enforces customer classification gate rules (eLite vs Managed Services vs Unknown/Other).
/// </summary>
public static class CustomerClassificationPolicy
{
    public static ClassificationRoutingOutcome Evaluate(
        CustomerClassification classification,
        bool isEmployeeVerified)
    {
        return classification switch
        {
            CustomerClassification.ELite when isEmployeeVerified => new(
                classification,
                JobStateMachine.ResolveClassificationGateTarget(classification, true),
                false,
                true,
                "Customer classified as eLite and verified by employee. Eligible to proceed."),

            CustomerClassification.ELite => new(
                classification,
                JobStateMachine.ResolveClassificationGateTarget(classification, false),
                false,
                false,
                "Customer classified as eLite; employee verification required before proceeding."),

            CustomerClassification.ManagedServices => new(
                classification,
                JobStateMachine.ResolveClassificationGateTarget(classification, isEmployeeVerified),
                true,
                false,
                "Managed Services customer detected. Workflow paused and routed to the PM Team."),

            _ => new(
                classification,
                JobStateMachine.ResolveClassificationGateTarget(classification, isEmployeeVerified),
                false,
                false,
                "Customer classification is unknown or requires company-approved routing confirmation.")
        };
    }
}
