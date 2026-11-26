using GcsAutomation.Application;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.AutomationWorker;
using GcsAutomation.AutomationWorker.Orchestration;
using GcsAutomation.AutomationWorker.Services;
using GcsAutomation.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddSingleton<EnvironmentLockCoordinator>();
builder.Services.AddSingleton<IPlaywrightBrowserSessionManager, PlaywrightBrowserSessionManager>();
builder.Services.AddScoped<StudioConnectionExecutor>();
builder.Services.AddScoped<PreCheckExecutor>();
builder.Services.AddScoped<TemplateBackupExecutor>();
builder.Services.AddScoped<SubformatResyncExecutor>();
builder.Services.AddScoped<RuleGroupResyncExecutor>();
builder.Services.AddScoped<ICurrentUserService, WorkerSystemUserService>();
builder.Services.AddScoped<IWorkflowNotificationPublisher, NoOpWorkerNotificationPublisher>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();

internal sealed class WorkerSystemUserService : ICurrentUserService
{
    public string IdentityId => "automation-worker";
    public string UserName => "AutomationWorker";
    public IReadOnlyCollection<string> Roles => ["Operator"];
    public bool IsAuthenticated => true;
}

internal sealed class NoOpWorkerNotificationPublisher : IWorkflowNotificationPublisher
{
    public Task PublishJobUpdateAsync(
        GcsAutomation.Application.Common.Models.WorkflowNotificationDto notification,
        CancellationToken cancellationToken = default) => Task.CompletedTask;
}
