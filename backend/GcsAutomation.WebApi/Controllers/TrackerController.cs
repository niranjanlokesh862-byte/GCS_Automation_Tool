namespace GcsAutomation.WebApi.Controllers;

using GcsAutomation.Application.Trackers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/jobs/{jobId:guid}/tracker")]
[Authorize]
public sealed class TrackerController : ControllerBase
{
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private readonly IDocumentManagementService _docService;

    public TrackerController(IDocumentManagementService docService) => _docService = docService;

    [HttpGet("preview")]
    public async Task<IActionResult> PreviewWorksheet(
        Guid jobId,
        [FromQuery] string? worksheet = null,
        [FromQuery] int maxRows = 100,
        CancellationToken cancellationToken = default)
    {
        var result = await _docService.PreviewTrackerWorksheetAsync(jobId, worksheet, maxRows, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpGet("download-original")]
    public async Task<IActionResult> DownloadOriginal(Guid jobId, CancellationToken cancellationToken = default)
    {
        var result = await _docService.DownloadTrackerFileAsync(jobId, originalCopy: true, cancellationToken);
        if (!result.Succeeded)
        {
            return NotFound(new { error = result.Error });
        }

        return File(result.Value.Content, ExcelContentType, result.Value.FileName);
    }

    [HttpGet("download-working")]
    public async Task<IActionResult> DownloadWorking(Guid jobId, CancellationToken cancellationToken = default)
    {
        var result = await _docService.DownloadTrackerFileAsync(jobId, originalCopy: false, cancellationToken);
        if (!result.Succeeded)
        {
            return NotFound(new { error = result.Error });
        }

        return File(result.Value.Content, ExcelContentType, result.Value.FileName);
    }
}
