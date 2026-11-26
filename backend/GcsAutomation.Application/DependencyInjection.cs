namespace GcsAutomation.Application;

using GcsAutomation.Application.Approvals;
using GcsAutomation.Application.Backups;
using GcsAutomation.Application.JapanWorkflow;
using GcsAutomation.Application.PreChecks;
using GcsAutomation.Application.Reports;
using GcsAutomation.Application.RuleGroupResync;
using GcsAutomation.Application.StudioSessions;
using GcsAutomation.Application.SubformatResync;
using GcsAutomation.Application.Tickets;
using GcsAutomation.Application.Trackers;
using GcsAutomation.Application.UpdateJobs;
using Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IUpdateJobService, UpdateJobService>();
        services.AddScoped<IApprovalService, ApprovalService>();
        services.AddScoped<IDocumentManagementService, DocumentManagementService>();
        services.AddScoped<ITicketAnalysisService, TicketAnalysisService>();
        services.AddScoped<IStudioConnectionService, StudioConnectionService>();
        services.AddScoped<IPreCheckService, PreCheckService>();
        services.AddScoped<ITemplateBackupService, TemplateBackupService>();
        services.AddScoped<ISubformatResyncService, SubformatResyncService>();
        services.AddScoped<IRuleGroupResyncService, RuleGroupResyncService>();
        services.AddScoped<IJapanWorkflowService, JapanWorkflowService>();
        services.AddScoped<IReportingService, ReportingService>();
        return services;
    }
}
