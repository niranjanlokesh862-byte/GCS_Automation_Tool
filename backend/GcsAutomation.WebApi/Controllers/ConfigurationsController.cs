namespace GcsAutomation.WebApi.Controllers;

using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Domain.Common;
using GcsAutomation.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

public sealed record UpsertConfigurationRequest(
    string Category,
    string ConfigKey,
    string ConfigValueJson,
    string? Description,
    bool IsActive = true);

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ConfigurationsController : ControllerBase
{
    private readonly IWorkflowConfigurationRepository _configRepo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _auditService;

    public ConfigurationsController(
        IWorkflowConfigurationRepository configRepo,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IAuditService auditService)
    {
        _configRepo = configRepo;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? category, CancellationToken cancellationToken = default)
    {
        var items = await _configRepo.ListActiveAsync(category, cancellationToken);
        return Ok(items);
    }

    [HttpPut]
    [Authorize(Roles = ApplicationRoles.Administrator)]
    public async Task<IActionResult> Upsert([FromBody] UpsertConfigurationRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Category) || string.IsNullOrWhiteSpace(request.ConfigKey))
        {
            return BadRequest(new { error = "Category and ConfigKey are required." });
        }

        var actor = string.IsNullOrWhiteSpace(_currentUser.UserName) ? "system" : _currentUser.UserName;
        var entity = new WorkflowConfiguration
        {
            Category = request.Category.Trim(),
            ConfigKey = request.ConfigKey.Trim(),
            ConfigValueJson = request.ConfigValueJson,
            Description = request.Description,
            IsActive = request.IsActive,
            CreatedBy = actor,
            ModifiedBy = actor
        };

        await _configRepo.UpsertAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            null,
            "WorkflowConfigurationUpserted",
            nameof(WorkflowConfiguration),
            $"{entity.Category}:{entity.ConfigKey}",
            $"Configuration {entity.Category}/{entity.ConfigKey} updated.",
            cancellationToken: cancellationToken);

        return Ok(entity);
    }
}
