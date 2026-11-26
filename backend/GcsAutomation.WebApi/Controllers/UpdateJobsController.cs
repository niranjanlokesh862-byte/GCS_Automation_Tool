namespace GcsAutomation.WebApi.Controllers;

using GcsAutomation.Application.UpdateJobs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class UpdateJobsController : ControllerBase
{
    private readonly IUpdateJobService _jobService;

    public UpdateJobsController(IUpdateJobService jobService) => _jobService = jobService;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int take = 50, CancellationToken cancellationToken = default)
    {
        var jobs = await _jobService.ListJobsAsync(take, cancellationToken);
        return Ok(jobs);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var job = await _jobService.GetJobAsync(id, cancellationToken);
        return job is null ? NotFound() : Ok(job);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUpdateJobRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _jobService.CreateJobAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            return BadRequest(new { error = result.Error });
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }
}
