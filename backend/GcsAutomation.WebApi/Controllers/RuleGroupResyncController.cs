namespace GcsAutomation.WebApi.Controllers;

using GcsAutomation.Application.RuleGroupResync;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/jobs/{jobId:guid}/rule-group-resync")]
[Authorize]
public sealed class RuleGroupResyncController : ControllerBase
{
    private readonly IRuleGroupResyncService _rgService;

    public RuleGroupResyncController(IRuleGroupResyncService rgService) => _rgService = rgService;

    [HttpGet]
    public async Task<IActionResult> GetSummary(Guid jobId, CancellationToken cancellationToken = default)
    {
        var result = await _rgService.GetSummaryAsync(jobId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { error = result.Error });
    }

    [HttpPost("initialize")]
    public async Task<IActionResult> Initialize(
        Guid jobId,
        [FromBody] InitializeRuleGroupQueueRequest? request,
        CancellationToken cancellationToken = default)
    {
        var result = await _rgService.InitializeQueueAsync(jobId, request ?? new InitializeRuleGroupQueueRequest(), cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("inspect")]
    public async Task<IActionResult> Inspect(
        Guid jobId,
        [FromBody] InspectRuleGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _rgService.InspectRuleGroupAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("force-resync/decide")]
    public async Task<IActionResult> DecideForceResync(
        Guid jobId,
        [FromBody] DecideRuleGroupForceResyncRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _rgService.DecideForceResyncAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("complete-item")]
    public async Task<IActionResult> CompleteItem(
        Guid jobId,
        [FromBody] RecordRuleGroupImportOutcomeRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _rgService.RecordImportOutcomeAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("continue-region")]
    public async Task<IActionResult> ContinueRegion(
        Guid jobId,
        [FromBody] ContinueRuleGroupRegionRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _rgService.ContinueAfterRegionAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }
}
