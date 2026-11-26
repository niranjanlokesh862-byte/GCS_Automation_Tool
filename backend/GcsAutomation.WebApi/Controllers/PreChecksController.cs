namespace GcsAutomation.WebApi.Controllers;

using GcsAutomation.Application.PreChecks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/jobs/{jobId:guid}/pre-check")]
[Authorize]
public sealed class PreChecksController : ControllerBase
{
    private readonly IPreCheckService _preCheckService;

    public PreChecksController(IPreCheckService preCheckService)
    {
        _preCheckService = preCheckService;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(Guid jobId, CancellationToken cancellationToken = default)
    {
        var result = await _preCheckService.GetSummaryAsync(jobId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { error = result.Error });
    }

    [HttpPost("evaluate")]
    public async Task<IActionResult> Evaluate(
        Guid jobId,
        [FromBody] StudioPreCheckObservation observation,
        CancellationToken cancellationToken = default)
    {
        var result = await _preCheckService.RecordAndEvaluateAsync(jobId, observation, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("regions/confirm")]
    public async Task<IActionResult> ConfirmRegions(
        Guid jobId,
        [FromBody] ConfirmRegionsRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _preCheckService.ConfirmRegionsAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("approve")]
    public async Task<IActionResult> Approve(
        Guid jobId,
        [FromBody] PreCheckApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _preCheckService.DecidePreCheckApprovalAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }
}
