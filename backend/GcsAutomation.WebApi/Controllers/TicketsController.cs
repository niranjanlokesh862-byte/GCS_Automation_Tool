namespace GcsAutomation.WebApi.Controllers;

using GcsAutomation.Application.Tickets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/jobs/{jobId:guid}/tickets")]
[Authorize]
public sealed class TicketsController : ControllerBase
{
    private readonly ITicketAnalysisService _ticketService;

    public TicketsController(ITicketAnalysisService ticketService) => _ticketService = ticketService;

    [HttpPost("analyze")]
    public async Task<IActionResult> Analyze(Guid jobId, CancellationToken cancellationToken = default)
    {
        var result = await _ticketService.AnalyzeTicketsAsync(jobId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpGet("fields")]
    public async Task<IActionResult> GetFields(Guid jobId, CancellationToken cancellationToken = default)
    {
        var result = await _ticketService.GetExtractedFieldsAsync(jobId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { error = result.Error });
    }

    [HttpPost("confirm")]
    public async Task<IActionResult> Confirm(
        Guid jobId,
        [FromBody] ConfirmTicketAnalysisRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _ticketService.ConfirmAndApplyClassificationAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }
}
