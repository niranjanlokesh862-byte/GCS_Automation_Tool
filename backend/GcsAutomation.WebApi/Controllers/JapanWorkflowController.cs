namespace GcsAutomation.WebApi.Controllers;

using GcsAutomation.Application.JapanWorkflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/jobs/{jobId:guid}/japan")]
[Authorize]
public sealed class JapanWorkflowController : ControllerBase
{
    private readonly IJapanWorkflowService _japanService;

    public JapanWorkflowController(IJapanWorkflowService japanService) => _japanService = japanService;

    [HttpGet]
    public async Task<IActionResult> GetStatus(Guid jobId, CancellationToken cancellationToken = default)
    {
        var result = await _japanService.GetStatusAsync(jobId, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : NotFound(new { error = result.Error });
    }

    [HttpPost("submit-instruction")]
    public async Task<IActionResult> SubmitInstruction(
        Guid jobId,
        [FromBody] SubmitJapanInstructionRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _japanService.SubmitExplicitInstructionAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }

    [HttpPost("decide")]
    public async Task<IActionResult> Decide(
        Guid jobId,
        [FromBody] DecideJapanWorkflowRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _japanService.DecideJapanWorkflowAsync(jobId, request, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : BadRequest(new { error = result.Error });
    }
}
