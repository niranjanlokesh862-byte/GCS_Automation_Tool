namespace GcsAutomation.WebApi.Controllers;

using GcsAutomation.Application.Approvals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ApprovalsController : ControllerBase
{
    private readonly IApprovalService _approvalService;

    public ApprovalsController(IApprovalService approvalService) => _approvalService = approvalService;

    [HttpGet("pending")]
    public async Task<IActionResult> ListPending([FromQuery] Guid? updateJobId, CancellationToken cancellationToken = default)
    {
        var pending = await _approvalService.ListPendingAsync(updateJobId, cancellationToken);
        return Ok(pending);
    }

    [HttpGet("history")]
    public async Task<IActionResult> ListHistory([FromQuery] Guid? updateJobId, CancellationToken cancellationToken = default)
    {
        var history = await _approvalService.ListHistoryAsync(updateJobId, cancellationToken);
        return Ok(history);
    }

    [HttpPost("{approvalId:guid}/decide")]
    public async Task<IActionResult> Decide(
        Guid approvalId,
        [FromBody] SubmitApprovalDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _approvalService.DecideAsync(approvalId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }
}
