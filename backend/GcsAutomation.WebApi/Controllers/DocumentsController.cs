namespace GcsAutomation.WebApi.Controllers;

using GcsAutomation.Application.Trackers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/jobs/{jobId:guid}/documents")]
[Authorize]
public sealed class DocumentsController : ControllerBase
{
    private readonly IDocumentManagementService _docService;

    public DocumentsController(IDocumentManagementService docService) => _docService = docService;

    [HttpGet]
    public async Task<IActionResult> GetJobDocuments(Guid jobId, CancellationToken cancellationToken = default)
    {
        var result = await _docService.GetJobDocumentsAsync(jobId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { error = result.Error });
    }

    [HttpPost("tickets")]
    [RequestSizeLimit(52_428_800)]
    public async Task<IActionResult> UploadTickets(
        Guid jobId,
        [FromForm] List<IFormFile> files,
        CancellationToken cancellationToken = default)
    {
        if (files is null || files.Count == 0)
        {
            return BadRequest(new { error = "At least one ticket file must be provided." });
        }

        var uploaded = new List<UploadedDocumentSummaryDto>();
        foreach (var file in files)
        {
            await using var ms = new MemoryStream();
            await file.CopyToAsync(ms, cancellationToken);
            ms.Position = 0;

            var result = await _docService.UploadTicketAsync(
                jobId, ms, file.FileName, file.ContentType, file.Length, cancellationToken);

            if (!result.Succeeded)
            {
                return BadRequest(new { error = result.Error, fileName = file.FileName });
            }
            uploaded.Add(result.Value!);
        }

        return Ok(uploaded);
    }

    [HttpPost("tracker")]
    [RequestSizeLimit(52_428_800)]
    public async Task<IActionResult> UploadTracker(
        Guid jobId,
        [FromForm] IFormFile file,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { error = "Excel tracker (.xlsx) file is required." });
        }

        await using var ms = new MemoryStream();
        await file.CopyToAsync(ms, cancellationToken);
        ms.Position = 0;

        var result = await _docService.UploadTrackerAsync(
            jobId, ms, file.FileName, file.ContentType, file.Length, cancellationToken);

        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("region-instructions")]
    [RequestSizeLimit(52_428_800)]
    public async Task<IActionResult> UploadRegionInstructions(
        Guid jobId,
        [FromForm] IFormFile file,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { error = "Region instruction (.xlsx) file is required." });
        }

        await using var ms = new MemoryStream();
        await file.CopyToAsync(ms, cancellationToken);
        ms.Position = 0;

        var result = await _docService.UploadRegionInstructionAsync(
            jobId, ms, file.FileName, file.ContentType, file.Length, cancellationToken);

        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }
}
