namespace GcsAutomation.AutomationWorker.Orchestration;

using GcsAutomation.Application.Backups;
using GcsAutomation.AutomationWorker.PageObjects;
using GcsAutomation.AutomationWorker.Services;

public sealed class TemplateBackupExecutor
{
    private readonly IPlaywrightBrowserSessionManager _sessionManager;

    public TemplateBackupExecutor(IPlaywrightBrowserSessionManager sessionManager)
    {
        _sessionManager = sessionManager;
    }

    public async Task<RecordRegionBackupInput> ExecuteRegionBackupAsync(
        Guid updateJobId,
        string regionCode,
        BackupSopPolicy policy,
        PowerDesignerSelectorProfile selectors,
        CancellationToken cancellationToken = default)
    {
        if (regionCode.Contains("Japan", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Japan is strictly excluded from standard template backup loops.");
        }

        var description = TemplateBackupService.FormatBackupDescription(policy, DateTimeOffset.UtcNow);
        var page = _sessionManager.GetActivePage(updateJobId);
        if (page is null)
        {
            return new RecordRegionBackupInput(
                regionCode,
                policy.BackupCode,
                description,
                policy.SourceTemplateName,
                false,
                "No active Studio browser session found.");
        }

        var pageObj = new PowerDesignerPage(_sessionManager);
        return await pageObj.CreateAndVerifyBackupAsync(
            updateJobId, page, regionCode, policy, description, selectors, cancellationToken);
    }
}
