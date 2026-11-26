namespace GcsAutomation.UnitTests;

using GcsAutomation.Application.Approvals;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Application.Customers;
using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.JapanWorkflow;
using GcsAutomation.Domain.UpdateJobs;

public sealed class DomainAndApplicationTests
{
    [Fact]
    public void ManagedServices_Must_Pause_And_Route_To_PmTeam()
    {
        var outcome = CustomerClassificationPolicy.Evaluate(CustomerClassification.ManagedServices, isEmployeeVerified: true);

        Assert.Equal(JobStatus.RoutedToPmTeam, outcome.ResultingStatus);
        Assert.True(outcome.RequiresPmTeamRouting);
        Assert.False(outcome.CanProceedToStudioConnection);
    }

    [Fact]
    public void ELite_Requires_Employee_Verification_Before_Studio_Connection()
    {
        var unverified = CustomerClassificationPolicy.Evaluate(CustomerClassification.ELite, isEmployeeVerified: false);
        var verified = CustomerClassificationPolicy.Evaluate(CustomerClassification.ELite, isEmployeeVerified: true);

        Assert.Equal(JobStatus.PausedClassificationReview, unverified.ResultingStatus);
        Assert.False(unverified.CanProceedToStudioConnection);

        Assert.Equal(JobStatus.ReadyForStudioConnection, verified.ResultingStatus);
        Assert.True(verified.CanProceedToStudioConnection);
    }

    [Fact]
    public void Unknown_Classification_Must_Pause_For_Confirmation()
    {
        var outcome = CustomerClassificationPolicy.Evaluate(CustomerClassification.Unknown, isEmployeeVerified: true);

        Assert.Equal(JobStatus.PausedClassificationReview, outcome.ResultingStatus);
        Assert.False(outcome.CanProceedToStudioConnection);
    }

    [Fact]
    public void Japan_Defaults_To_NotProcessed_Without_Explicit_Instruction()
    {
        Assert.False(JapanIsolationPolicy.CanProcessJapan(false, true, true));
        Assert.False(JapanIsolationPolicy.CanProcessJapan(true, false, true));
        Assert.False(JapanIsolationPolicy.CanProcessJapan(true, true, false));
        Assert.True(JapanIsolationPolicy.CanProcessJapan(true, true, true));

        Assert.Equal(
            WorkflowStepStatus.NotProcessedExplicitInstructionRequired,
            JapanIsolationPolicy.GetInitialJapanStepStatus(hasExplicitInstruction: false));
    }

    [Fact]
    public void Japan_Destructive_Operation_Requires_All_Four_Safety_Gates()
    {
        Assert.False(JapanIsolationPolicy.CanExecuteDestructiveJapanOperation(false, true, true, true));
        Assert.False(JapanIsolationPolicy.CanExecuteDestructiveJapanOperation(true, false, true, true));
        Assert.False(JapanIsolationPolicy.CanExecuteDestructiveJapanOperation(true, true, false, true));
        Assert.False(JapanIsolationPolicy.CanExecuteDestructiveJapanOperation(true, true, true, false));
        Assert.True(JapanIsolationPolicy.CanExecuteDestructiveJapanOperation(true, true, true, true));
    }

    [Fact]
    public void JobStateMachine_Rejects_Invalid_Direct_Jump_From_Draft_To_Completed()
    {
        Assert.False(JobStateMachine.CanTransition(JobStatus.Draft, JobStatus.Completed));
        Assert.Throws<InvalidOperationException>(() =>
            JobStateMachine.EnsureCanTransition(JobStatus.Draft, JobStatus.Completed));
    }

    [Fact]
    public async Task ApprovalService_Requests_And_Decides_Without_AutoApproval()
    {
        var repo = new InMemoryApprovalRepository();
        var service = new ApprovalService(
            repo,
            new FakeUser(),
            new FakeAudit(),
            new FakeRedactor(),
            new FakeUnitOfWork());

        var jobId = Guid.NewGuid();
        var created = await service.RequestApprovalAsync(
            jobId,
            null,
            ApprovalType.ForceResync,
            "Force Resync Confirmation",
            "This item is currently showing No Change. Do you want to proceed with Force Resync?",
            "EU - Supplement");

        Assert.True(created.Succeeded);
        Assert.Equal(ApprovalDecision.Pending, created.Value!.Decision);

        var decided = await service.DecideAsync(
            created.Value.Id,
            new SubmitApprovalDecisionRequest(ApprovalDecision.Approved, "Confirmed by operator"));

        Assert.True(decided.Succeeded);
        Assert.Equal(ApprovalDecision.Approved, decided.Value!.Decision);
    }

    private sealed class InMemoryApprovalRepository : IApprovalRepository
    {
        private readonly List<WorkflowApproval> _items = [];

        public Task<WorkflowApproval?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.FirstOrDefault(x => x.Id == id));

        public Task<IReadOnlyList<WorkflowApproval>> ListPendingForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<WorkflowApproval>>(_items.Where(x => x.UpdateJobId == updateJobId && x.Decision == ApprovalDecision.Pending).ToList());

        public Task<IReadOnlyList<WorkflowApproval>> ListAllPendingAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<WorkflowApproval>>(_items.Where(x => x.Decision == ApprovalDecision.Pending).ToList());

        public Task<IReadOnlyList<WorkflowApproval>> ListHistoryAsync(Guid? updateJobId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<WorkflowApproval>>(_items);

        public Task AddAsync(WorkflowApproval approval, CancellationToken cancellationToken = default)
        {
            _items.Add(approval);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeUser : ICurrentUserService
    {
        public string IdentityId => "op-1";
        public string UserName => "operator@internal";
        public IReadOnlyCollection<string> Roles => ["Operator"];
        public bool IsAuthenticated => true;
    }

    private sealed class FakeAudit : IAuditService
    {
        public Task RecordAsync(Guid? updateJobId, string eventType, string entityName, string? entityId, string summary, string? metadataJson = null, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeRedactor : ISecretRedactor
    {
        public string Redact(string? input) => input ?? string.Empty;
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
    }
}
