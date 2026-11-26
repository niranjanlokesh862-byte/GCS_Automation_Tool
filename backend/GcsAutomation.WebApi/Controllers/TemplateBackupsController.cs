namespace GcsAutomation.WebApi.Controllers;

using GcsAutomation.Application.Backups;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/jobs/{jobId:guid}/backups")]
[Authorize]
public sealed class TemplateBackupsController : ControllerBase
{
    private readonly ITemplateBackupService _backupService;

    public TemplateBackupsController(ITemplateBackupService backupService)
    {
        _backupService = backupService;
    }

    [HttpGet]
    public async Task<IActionResult> GetSummary(Guid jobId, CancellationToken cancellationToken = default)
    {
        var result = await _backupService.GetSummaryAsync(jobId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { error = result.Error });
    }

    [HttpPost("record")]
    public async Task<IActionResult> Record(
        Guid jobId,
        [FromBody] RecordRegionBackupInput input,
        CancellationToken cancellationToken = default)
    {
        var result = await _backupService.RecordBackupOutcomeAsync(jobId, input, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("confirm")]
    public async Task<IActionResult> Confirm(
        Guid jobId,
        [FromBody] ConfirmBackupsRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _backupService.ConfirmBackupCompletionAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }
}
