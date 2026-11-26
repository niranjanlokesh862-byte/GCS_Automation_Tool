namespace GcsAutomation.Infrastructure;

using GcsAutomation.Application.Backups;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.PreChecks;
using GcsAutomation.Application.Reports;
using GcsAutomation.Application.RuleGroupResync;
using GcsAutomation.Application.StudioSessions;
using GcsAutomation.Application.SubformatResync;
using GcsAutomation.Infrastructure.Audit;
using GcsAutomation.Infrastructure.DocumentParsing;
using GcsAutomation.Infrastructure.Excel;
using GcsAutomation.Infrastructure.Persistence;
using GcsAutomation.Infrastructure.Persistence.Repositories;
using GcsAutomation.Infrastructure.Security;
using GcsAutomation.Infrastructure.Storage;
using GcsAutomation.Infrastructure.StudioSessions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("GcsAutomationDb");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = "Server=localhost;Database=GcsAutomationDev;Trusted_Connection=True;TrustServerCertificate=True;";
        }

        services.AddDbContext<GcsDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(GcsDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure(maxRetryCount: 3);
            }));

        services.AddDataProtection();
        services.AddSingleton<ISecretRedactor, RegexSecretRedactor>();
        services.AddSingleton<IVolatileCredentialStore, InMemoryVolatileCredentialStore>();

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<GcsDbContext>());
        services.AddScoped<IUpdateJobRepository, UpdateJobRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IApprovalRepository, ApprovalRepository>();
        services.AddScoped<IWorkflowConfigurationRepository, WorkflowConfigurationRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IStudioSessionRepository, StudioSessionRepository>();
        services.AddScoped<IPreCheckRepository, PreCheckRepository>();
        services.AddScoped<IBackupRepository, BackupRepository>();
        services.AddScoped<ISubformatResyncRepository, SubformatResyncRepository>();
        services.AddScoped<IRuleGroupResyncRepository, RuleGroupResyncRepository>();
        services.AddScoped<IReportingRepository, ReportingRepository>();
        services.AddScoped<IStudioUrlValidator, StudioUrlValidator>();
        services.AddScoped<IAuditService, AuditService>();

        services.AddSingleton<IFileSecurityValidator, FileSecurityValidator>();
        services.AddScoped<IMalwareScanner, ConfiguredMalwareScanner>();
        services.AddSingleton<IDocumentStorageService, LocalImmutableDocumentStorageService>();
        services.AddSingleton<ITrackerWorkbookService, ClosedXmlTrackerWorkbookService>();
        services.AddSingleton<IRegionInstructionParser, ClosedXmlRegionInstructionParser>();

        services.AddSingleton<ITicketDocumentParser, DocxTicketParser>();
        services.AddSingleton<ITicketDocumentParser, XlsxTicketParser>();
        services.AddSingleton<ITicketDocumentParser, TextTicketParser>();
        services.AddSingleton<ITicketDocumentParser, PdfTicketParser>();
        services.AddSingleton<ITicketDocumentParser, ImageTicketParser>();

        return services;
    }
}
