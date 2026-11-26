namespace GcsAutomation.WebApi.Controllers;

using GcsAutomation.Application.SubformatResync;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/jobs/{jobId:guid}/subformat-resync")]
[Authorize]
public sealed class SubformatResyncController : ControllerBase
{
    private readonly ISubformatResyncService _subformatService;

    public SubformatResyncController(ISubformatResyncService subformatService)
    {
        _subformatService = subformatService;
    }

    [HttpGet]
    public async Task<IActionResult> GetSummary(Guid jobId, CancellationToken cancellationToken = default)
    {
        var result = await _subformatService.GetSummaryAsync(jobId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { error = result.Error });
    }

    [HttpPost("initialize")]
    public async Task<IActionResult> Initialize(
        Guid jobId,
        [FromBody] InitializeSubformatQueueRequest? request,
        CancellationToken cancellationToken = default)
    {
        var result = await _subformatService.InitializeQueueAsync(jobId, request ?? new InitializeSubformatQueueRequest(), cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("inspect-item")]
    public async Task<IActionResult> InspectItem(
        Guid jobId,
        [FromBody] InspectSubformatItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _subformatService.InspectItemAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("force-resync/decide")]
    public async Task<IActionResult> DecideForceResync(
        Guid jobId,
        [FromBody] DecideForceResyncRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _subformatService.DecideForceResyncAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("complete-item")]
    public async Task<IActionResult> RecordImportOutcome(
        Guid jobId,
        [FromBody] RecordSubformatImportOutcomeRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _subformatService.RecordImportOutcomeAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("continue")]
    public async Task<IActionResult> ContinueCheckpoint(
        Guid jobId,
        [FromBody] ContinueSubformatCheckpointRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _subformatService.ContinueCheckpointAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }
}
