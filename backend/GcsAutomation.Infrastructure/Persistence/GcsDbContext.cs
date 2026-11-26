namespace GcsAutomation.Infrastructure.Persistence;

using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.Audit;
using GcsAutomation.Domain.Backups;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Customers;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.PreChecks;
using GcsAutomation.Domain.Regions;
using GcsAutomation.Domain.RuleGroupResync;
using GcsAutomation.Domain.StudioSessions;
using GcsAutomation.Domain.SubformatResync;
using GcsAutomation.Domain.Tickets;
using GcsAutomation.Domain.Trackers;
using GcsAutomation.Domain.UpdateJobs;
using Microsoft.EntityFrameworkCore;

public sealed class GcsDbContext : DbContext, IUnitOfWork
{
    public GcsDbContext(DbContextOptions<GcsDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerEnvironment> CustomerEnvironments => Set<CustomerEnvironment>();
    public DbSet<UpdateJob> UpdateJobs => Set<UpdateJob>();
    public DbSet<TicketDocument> TicketDocuments => Set<TicketDocument>();
    public DbSet<TrackerDocument> TrackerDocuments => Set<TrackerDocument>();
    public DbSet<RegionInstructionDocument> RegionInstructionDocuments => Set<RegionInstructionDocument>();
    public DbSet<ExtractedTicketField> ExtractedTicketFields => Set<ExtractedTicketField>();
    public DbSet<StudioSessionMetadata> StudioSessions => Set<StudioSessionMetadata>();
    public DbSet<StudioVersionCheck> StudioVersionChecks => Set<StudioVersionCheck>();
    public DbSet<ChemAdvisorCheck> ChemAdvisorChecks => Set<ChemAdvisorCheck>();
    public DbSet<RegionDiscovery> RegionDiscoveries => Set<RegionDiscovery>();
    public DbSet<PreCheckResult> PreCheckResults => Set<PreCheckResult>();
    public DbSet<BackupRecord> BackupRecords => Set<BackupRecord>();
    public DbSet<SubformatRecord> SubformatRecords => Set<SubformatRecord>();
    public DbSet<RuleGroupRecord> RuleGroupRecords => Set<RuleGroupRecord>();
    public DbSet<WorkflowStep> WorkflowSteps => Set<WorkflowStep>();
    public DbSet<WorkflowApproval> WorkflowApprovals => Set<WorkflowApproval>();
    public DbSet<ForceResyncApproval> ForceResyncApprovals => Set<ForceResyncApproval>();
    public DbSet<ExecutionAttempt> ExecutionAttempts => Set<ExecutionAttempt>();
    public DbSet<EvidenceFile> EvidenceFiles => Set<EvidenceFile>();
    public DbSet<TrackerUpdate> TrackerUpdates => Set<TrackerUpdate>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<WorkflowConfiguration> WorkflowConfigurations => Set<WorkflowConfiguration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GcsDbContext).Assembly);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<AuditEvent>())
        {
            if (entry.State is EntityState.Modified or EntityState.Deleted)
            {
                throw new InvalidOperationException("AuditEvents are append-only and cannot be modified or deleted.");
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
