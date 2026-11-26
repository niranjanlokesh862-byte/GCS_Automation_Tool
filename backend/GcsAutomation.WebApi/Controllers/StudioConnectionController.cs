namespace GcsAutomation.WebApi.Controllers;

using GcsAutomation.Application.StudioSessions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/jobs/{jobId:guid}/studio-connection")]
[Authorize]
public sealed class StudioConnectionController : ControllerBase
{
    private readonly IStudioConnectionService _connectionService;

    public StudioConnectionController(IStudioConnectionService connectionService)
    {
        _connectionService = connectionService;
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetStatus(Guid jobId, CancellationToken cancellationToken = default)
    {
        var result = await _connectionService.GetLatestSessionAsync(jobId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { error = result.Error });
    }

    [HttpPost("validate-url")]
    public async Task<IActionResult> ValidateUrl(
        Guid jobId,
        [FromBody] ValidateStudioUrlRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _connectionService.ValidateUrlAsync(jobId, request.StudioUrl, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { error = result.Error });
    }

    [HttpPost("connect")]
    public async Task<IActionResult> Connect(
        Guid jobId,
        [FromBody] ConnectStudioRequest request,
        CancellationToken cancellationToken = default)
    {
        // Note: request.Password is never logged and only stored in volatile protected memory.
        var result = await _connectionService.InitiateConnectionAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("mark-mfa")]
    public async Task<IActionResult> MarkMfa(
        Guid jobId,
        [FromBody] ConfirmMfaRequest? request,
        CancellationToken cancellationToken = default)
    {
        var result = await _connectionService.MarkMfaRequiredAsync(jobId, request?.Remarks, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("confirm-mfa")]
    public async Task<IActionResult> ConfirmMfa(
        Guid jobId,
        [FromBody] ConfirmMfaRequest? request,
        CancellationToken cancellationToken = default)
    {
        var result = await _connectionService.ConfirmMfaCompletedAsync(jobId, request?.Remarks, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("disconnect")]
    public async Task<IActionResult> Disconnect(
        Guid jobId,
        [FromBody] DisconnectStudioRequest? request,
        CancellationToken cancellationToken = default)
    {
        var result = await _connectionService.DisconnectAsync(jobId, request?.Reason, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }
}
