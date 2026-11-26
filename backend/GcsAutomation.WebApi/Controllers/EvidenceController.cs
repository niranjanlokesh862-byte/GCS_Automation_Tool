namespace GcsAutomation.WebApi.Controllers;

using GcsAutomation.Application.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/jobs/{jobId:guid}/evidence")]
[Authorize]
public sealed class EvidenceController : ControllerBase
{
    private readonly IReportingService _reportingService;

    public EvidenceController(IReportingService reportingService) => _reportingService = reportingService;

    [HttpGet]
    public async Task<IActionResult> List(Guid jobId, CancellationToken cancellationToken = default)
    {
        var result = await _reportingService.ListEvidenceAsync(jobId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { error = result.Error });
    }

    [HttpGet("{evidenceId:guid}/file")]
    public async Task<IActionResult> GetFile(Guid jobId, Guid evidenceId, CancellationToken cancellationToken = default)
    {
        var result = await _reportingService.OpenEvidenceFileAsync(jobId, evidenceId, cancellationToken);
        if (!result.Succeeded) return NotFound(new { error = result.Error });

        return File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
    }
}
