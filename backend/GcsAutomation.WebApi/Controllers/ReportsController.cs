namespace GcsAutomation.WebApi.Controllers;

using System.Text;
using GcsAutomation.Application.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/jobs/{jobId:guid}/reports")]
[Authorize]
public sealed class ReportsController : ControllerBase
{
    private readonly IReportingService _reportingService;

    public ReportsController(IReportingService reportingService) => _reportingService = reportingService;

    [HttpGet("package")]
    public async Task<IActionResult> GetPackage(Guid jobId, CancellationToken cancellationToken = default)
    {
        var result = await _reportingService.GetJobReportPackageAsync(jobId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { error = result.Error });
    }

    [HttpPost("finalize-tracker")]
    public async Task<IActionResult> FinalizeTracker(Guid jobId, CancellationToken cancellationToken = default)
    {
        var result = await _reportingService.FinalizeCompletedTrackerAsync(jobId, cancellationToken);
        return result.Succeeded ? Ok(new { completedTrackerPath = result.Value }) : BadRequest(new { error = result.Error });
    }

    [HttpPost("final-approve")]
    public async Task<IActionResult> FinalApprove(
        Guid jobId,
        [FromBody] FinalApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _reportingService.FinalizeJobApprovalAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpGet("audit-export")]
    public async Task<IActionResult> ExportAuditCsv(Guid jobId, CancellationToken cancellationToken = default)
    {
        var result = await _reportingService.ExportAuditCsvAsync(jobId, cancellationToken);
        if (!result.Succeeded) return NotFound(new { error = result.Error });

        var bytes = Encoding.UTF8.GetBytes(result.Value!);
        return File(bytes, "text/csv; charset=utf-8", $"AuditHistory_{jobId:N}.csv");
    }
}
