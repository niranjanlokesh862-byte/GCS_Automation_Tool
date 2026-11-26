namespace GcsAutomation.Infrastructure.Persistence.Configurations;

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
using Microsoft.EntityFrameworkCore.Metadata.Builders;

internal static class AuditableConfigurationExtensions
{
    public static void ConfigureAuditable<T>(this EntityTypeBuilder<T> builder) where T : AuditableEntity
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CreatedBy).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ModifiedBy).HasMaxLength(200);
        builder.Property(x => x.RowVersion).IsRowVersion();
    }
}

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.ConfigureAuditable();
        builder.Property(x => x.ExternalIdentityId).HasMaxLength(200).IsRequired();
        builder.Property(x => x.UserName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(320).IsRequired();
        builder.HasIndex(x => x.ExternalIdentityId).IsUnique();
        builder.HasIndex(x => x.UserName);
    }
}

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");
        builder.ConfigureAuditable();
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.HasIndex(x => x.Name).IsUnique();
    }
}

internal sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("UserRoles");
        builder.HasKey(x => new { x.UserId, x.RoleId });
        builder.HasOne(x => x.User).WithMany(u => u.UserRoles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Role).WithMany(r => r.UserRoles).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");
        builder.ConfigureAuditable();
        builder.Property(x => x.CustomerCode).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(250).IsRequired();
        builder.Property(x => x.DefaultClassification).HasConversion<string>().HasMaxLength(50);
        builder.HasIndex(x => x.CustomerCode).IsUnique();
    }
}

internal sealed class CustomerEnvironmentConfiguration : IEntityTypeConfiguration<CustomerEnvironment>
{
    public void Configure(EntityTypeBuilder<CustomerEnvironment> builder)
    {
        builder.ToTable("CustomerEnvironments");
        builder.ConfigureAuditable();
        builder.Property(x => x.EnvironmentName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.EnvironmentType).HasConversion<string>().HasMaxLength(40);
        builder.Property(x => x.StudioBaseUrl).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ExpectedStudioVersion).HasMaxLength(100);
        builder.HasIndex(x => new { x.CustomerId, x.EnvironmentName }).IsUnique();
        builder.HasOne(x => x.Customer).WithMany(c => c.Environments).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class UpdateJobConfiguration : IEntityTypeConfiguration<UpdateJob>
{
    public void Configure(EntityTypeBuilder<UpdateJob> builder)
    {
        builder.ToTable("UpdateJobs");
        builder.ConfigureAuditable();
        builder.Property(x => x.JobReferenceNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.EnvironmentType).HasConversion<string>().HasMaxLength(40);
        builder.Property(x => x.CustomerClassification).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.TicketNumber).HasMaxLength(100).IsRequired();
        builder.Property(x => x.RequestedQuarter).HasMaxLength(50).IsRequired();
        builder.Property(x => x.StudioUrl).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(60);
        builder.Property(x => x.StatusReason).HasMaxLength(1000);
        builder.HasIndex(x => x.JobReferenceNumber).IsUnique();
        builder.HasIndex(x => new { x.CustomerEnvironmentId, x.Status });

        builder.HasOne(x => x.Customer).WithMany(c => c.UpdateJobs).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.CustomerEnvironment).WithMany().HasForeignKey(x => x.CustomerEnvironmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.AssignedEmployee).WithMany().HasForeignKey(x => x.AssignedEmployeeId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TicketDocumentConfiguration : IEntityTypeConfiguration<TicketDocument>
{
    public void Configure(EntityTypeBuilder<TicketDocument> builder)
    {
        builder.ToTable("TicketDocuments");
        builder.ConfigureAuditable();
        builder.Property(x => x.OriginalFileName).HasMaxLength(260).IsRequired();
        builder.Property(x => x.StoredRelativePath).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(150).IsRequired();
        builder.Property(x => x.FileExtension).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Sha256Hash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ScanStatus).HasConversion<string>().HasMaxLength(40);
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.TicketDocuments).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TrackerDocumentConfiguration : IEntityTypeConfiguration<TrackerDocument>
{
    public void Configure(EntityTypeBuilder<TrackerDocument> builder)
    {
        builder.ToTable("TrackerDocuments");
        builder.ConfigureAuditable();
        builder.Property(x => x.OriginalFileName).HasMaxLength(260).IsRequired();
        builder.Property(x => x.OriginalStoredPath).HasMaxLength(500).IsRequired();
        builder.Property(x => x.WorkingCopyPath).HasMaxLength(500);
        builder.Property(x => x.CompletedCopyPath).HasMaxLength(500);
        builder.Property(x => x.OriginalSha256Hash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ScanStatus).HasConversion<string>().HasMaxLength(40);
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.TrackerDocuments).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class RegionInstructionDocumentConfiguration : IEntityTypeConfiguration<RegionInstructionDocument>
{
    public void Configure(EntityTypeBuilder<RegionInstructionDocument> builder)
    {
        builder.ToTable("RegionInstructionDocuments");
        builder.ConfigureAuditable();
        builder.Property(x => x.OriginalFileName).HasMaxLength(260).IsRequired();
        builder.Property(x => x.StoredRelativePath).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Sha256Hash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ScanStatus).HasConversion<string>().HasMaxLength(40);
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.RegionInstructionDocuments).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ExtractedTicketFieldConfiguration : IEntityTypeConfiguration<ExtractedTicketField>
{
    public void Configure(EntityTypeBuilder<ExtractedTicketField> builder)
    {
        builder.ToTable("ExtractedTicketFields");
        builder.ConfigureAuditable();
        builder.Property(x => x.FieldName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.ExtractedValue).HasMaxLength(2000);
        builder.Property(x => x.ConfirmedValue).HasMaxLength(2000);
        builder.Property(x => x.SourcePageOrLocation).HasMaxLength(200);
        builder.Property(x => x.ConfirmedBy).HasMaxLength(200);
        builder.HasIndex(x => new { x.UpdateJobId, x.FieldName });
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.ExtractedTicketFields).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.SourceTicketDocument).WithMany().HasForeignKey(x => x.SourceTicketDocumentId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class StudioSessionMetadataConfiguration : IEntityTypeConfiguration<StudioSessionMetadata>
{
    public void Configure(EntityTypeBuilder<StudioSessionMetadata> builder)
    {
        builder.ToTable("StudioSessions");
        builder.ConfigureAuditable();
        builder.Property(x => x.TargetStudioUrl).HasMaxLength(500).IsRequired();
        builder.Property(x => x.SessionState).HasConversion<string>().HasMaxLength(40);
        builder.Property(x => x.TerminationReason).HasMaxLength(500);
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.StudioSessions).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.CustomerEnvironment).WithMany().HasForeignKey(x => x.CustomerEnvironmentId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class StudioVersionCheckConfiguration : IEntityTypeConfiguration<StudioVersionCheck>
{
    public void Configure(EntityTypeBuilder<StudioVersionCheck> builder)
    {
        builder.ToTable("StudioVersionChecks");
        builder.ConfigureAuditable();
        builder.Property(x => x.DetectedVersion).HasMaxLength(100);
        builder.Property(x => x.DetectedPatch).HasMaxLength(100);
        builder.Property(x => x.ExpectedVersion).HasMaxLength(100);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(40);
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.StudioVersionChecks).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ChemAdvisorCheckConfiguration : IEntityTypeConfiguration<ChemAdvisorCheck>
{
    public void Configure(EntityTypeBuilder<ChemAdvisorCheck> builder)
    {
        builder.ToTable("ChemAdvisorChecks");
        builder.ConfigureAuditable();
        builder.Property(x => x.DetectedQuarterRelease).HasMaxLength(100);
        builder.Property(x => x.TicketTargetQuarter).HasMaxLength(100);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(40);
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.ChemAdvisorChecks).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class RegionDiscoveryConfiguration : IEntityTypeConfiguration<RegionDiscovery>
{
    public void Configure(EntityTypeBuilder<RegionDiscovery> builder)
    {
        builder.ToTable("RegionDiscoveries");
        builder.ConfigureAuditable();
        builder.Property(x => x.SourceScreen).HasMaxLength(100).IsRequired();
        builder.Property(x => x.RegionCodeOrName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Category).HasConversion<string>().HasMaxLength(40);
        builder.HasIndex(x => new { x.UpdateJobId, x.SourceScreen, x.RegionCodeOrName }).IsUnique();
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.RegionDiscoveries).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PreCheckResultConfiguration : IEntityTypeConfiguration<PreCheckResult>
{
    public void Configure(EntityTypeBuilder<PreCheckResult> builder)
    {
        builder.ToTable("PreCheckResults");
        builder.ConfigureAuditable();
        builder.Property(x => x.CheckCategory).HasMaxLength(100).IsRequired();
        builder.Property(x => x.CheckName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ExpectedValue).HasMaxLength(500);
        builder.Property(x => x.DetectedValue).HasMaxLength(500);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(40);
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.PreCheckResults).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BackupRecordConfiguration : IEntityTypeConfiguration<BackupRecord>
{
    public void Configure(EntityTypeBuilder<BackupRecord> builder)
    {
        builder.ToTable("BackupRecords");
        builder.ConfigureAuditable();
        builder.Property(x => x.RegionCode).HasMaxLength(100).IsRequired();
        builder.Property(x => x.BackupCode).HasMaxLength(100).IsRequired();
        builder.Property(x => x.BackupDescription).HasMaxLength(250).IsRequired();
        builder.Property(x => x.SourceTemplateName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CompletionResult).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => new { x.UpdateJobId, x.RegionCode, x.BackupCode });
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.BackupRecords).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.EvidenceFile).WithMany().HasForeignKey(x => x.EvidenceFileId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class SubformatRecordConfiguration : IEntityTypeConfiguration<SubformatRecord>
{
    public void Configure(EntityTypeBuilder<SubformatRecord> builder)
    {
        builder.ToTable("SubformatRecords");
        builder.ConfigureAuditable();
        builder.Property(x => x.RegionCode).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ItemType).HasConversion<string>().HasMaxLength(40);
        builder.Property(x => x.ItemDescription).HasMaxLength(300).IsRequired();
        builder.Property(x => x.StepStatus).HasConversion<string>().HasMaxLength(60);
        builder.HasIndex(x => new { x.UpdateJobId, x.RegionCode, x.ExecutionOrder });
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.SubformatRecords).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.EvidenceFile).WithMany().HasForeignKey(x => x.EvidenceFileId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class RuleGroupRecordConfiguration : IEntityTypeConfiguration<RuleGroupRecord>
{
    public void Configure(EntityTypeBuilder<RuleGroupRecord> builder)
    {
        builder.ToTable("RuleGroupRecords");
        builder.ConfigureAuditable();
        builder.Property(x => x.RegionOrCategoryName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Category).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.RuleGroupName).HasMaxLength(300).IsRequired();
        builder.Property(x => x.StepStatus).HasConversion<string>().HasMaxLength(60);
        builder.HasIndex(x => new { x.UpdateJobId, x.RegionOrCategoryName, x.ExecutionOrder });
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.RuleGroupRecords).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.EvidenceFile).WithMany().HasForeignKey(x => x.EvidenceFileId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class WorkflowStepConfiguration : IEntityTypeConfiguration<WorkflowStep>
{
    public void Configure(EntityTypeBuilder<WorkflowStep> builder)
    {
        builder.ToTable("WorkflowSteps");
        builder.ConfigureAuditable();
        builder.Property(x => x.StepType).HasConversion<string>().HasMaxLength(60);
        builder.Property(x => x.StepName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.RegionCode).HasMaxLength(100);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(60);
        builder.HasIndex(x => new { x.UpdateJobId, x.SequenceOrder });
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.WorkflowSteps).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class WorkflowApprovalConfiguration : IEntityTypeConfiguration<WorkflowApproval>
{
    public void Configure(EntityTypeBuilder<WorkflowApproval> builder)
    {
        builder.ToTable("WorkflowApprovals");
        builder.ConfigureAuditable();
        builder.Property(x => x.ApprovalType).HasConversion<string>().HasMaxLength(60);
        builder.Property(x => x.PromptTitle).HasMaxLength(250).IsRequired();
        builder.Property(x => x.PromptMessage).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.RequestedBy).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Decision).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.DecidedBy).HasMaxLength(200);
        builder.Property(x => x.RelatedStudioRecord).HasMaxLength(300);
        builder.HasIndex(x => new { x.UpdateJobId, x.Decision });
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.WorkflowApprovals).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.WorkflowStep).WithMany().HasForeignKey(x => x.WorkflowStepId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.EvidenceFile).WithMany().HasForeignKey(x => x.EvidenceFileId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class ForceResyncApprovalConfiguration : IEntityTypeConfiguration<ForceResyncApproval>
{
    public void Configure(EntityTypeBuilder<ForceResyncApproval> builder)
    {
        builder.ToTable("ForceResyncApprovals");
        builder.ConfigureAuditable();
        builder.Property(x => x.ModuleName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.RegionCode).HasMaxLength(100).IsRequired();
        builder.Property(x => x.RecordName).HasMaxLength(300).IsRequired();
        builder.Property(x => x.ObservedActionBefore).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Decision).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.ObservedActionAfter).HasMaxLength(100);
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.ForceResyncApprovals).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.WorkflowApproval).WithMany().HasForeignKey(x => x.WorkflowApprovalId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class ExecutionAttemptConfiguration : IEntityTypeConfiguration<ExecutionAttempt>
{
    public void Configure(EntityTypeBuilder<ExecutionAttempt> builder)
    {
        builder.ToTable("ExecutionAttempts");
        builder.ConfigureAuditable();
        builder.Property(x => x.IdempotencyKey).HasMaxLength(200).IsRequired();
        builder.Property(x => x.OperationName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.TargetRecordKey).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(60).IsRequired();
        builder.HasIndex(x => x.IdempotencyKey).IsUnique();
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.ExecutionAttempts).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.WorkflowStep).WithMany(s => s.ExecutionAttempts).HasForeignKey(x => x.WorkflowStepId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class EvidenceFileConfiguration : IEntityTypeConfiguration<EvidenceFile>
{
    public void Configure(EntityTypeBuilder<EvidenceFile> builder)
    {
        builder.ToTable("EvidenceFiles");
        builder.ConfigureAuditable();
        builder.Property(x => x.EvidenceType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.RegionCode).HasMaxLength(100);
        builder.Property(x => x.RelatedRecordName).HasMaxLength(300);
        builder.Property(x => x.FileName).HasMaxLength(260).IsRequired();
        builder.Property(x => x.StoredRelativePath).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Sha256Hash).HasMaxLength(64).IsRequired();
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.EvidenceFiles).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TrackerUpdateConfiguration : IEntityTypeConfiguration<TrackerUpdate>
{
    public void Configure(EntityTypeBuilder<TrackerUpdate> builder)
    {
        builder.ToTable("TrackerUpdates");
        builder.ConfigureAuditable();
        builder.Property(x => x.WorksheetName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.CellAddress).HasMaxLength(32).IsRequired();
        builder.Property(x => x.PreviousValue).HasMaxLength(1000);
        builder.Property(x => x.NewValue).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.WorkflowStep).HasConversion<string>().HasMaxLength(60);
        builder.Property(x => x.RegionCode).HasMaxLength(100);
        builder.HasOne(x => x.UpdateJob).WithMany(j => j.TrackerUpdates).HasForeignKey(x => x.UpdateJobId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.TrackerDocument).WithMany().HasForeignKey(x => x.TrackerDocumentId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> builder)
    {
        builder.ToTable("AuditEvents");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CorrelationId).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EventType).HasMaxLength(150).IsRequired();
        builder.Property(x => x.ActorIdentity).HasMaxLength(200).IsRequired();
        builder.Property(x => x.EntityName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.EntityId).HasMaxLength(100);
        builder.Property(x => x.Summary).HasMaxLength(2000).IsRequired();
        builder.HasIndex(x => new { x.UpdateJobId, x.OccurredAtUtc });
    }
}

internal sealed class WorkflowConfigurationEntityConfiguration : IEntityTypeConfiguration<WorkflowConfiguration>
{
    public void Configure(EntityTypeBuilder<WorkflowConfiguration> builder)
    {
        builder.ToTable("WorkflowConfigurations");
        builder.ConfigureAuditable();
        builder.Property(x => x.Category).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ConfigKey).HasMaxLength(150).IsRequired();
        builder.Property(x => x.ConfigValueJson).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasIndex(x => new { x.Category, x.ConfigKey }).IsUnique();
    }
}
