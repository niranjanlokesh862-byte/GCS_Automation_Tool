namespace GcsAutomation.Application.PreChecks;

using System.Text.Json;
using GcsAutomation.Application.Approvals;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.PreChecks;
using GcsAutomation.Domain.Regions;
using GcsAutomation.Domain.UpdateJobs;

/// <summary>
/// Evaluates Studio Pre-Check results and enforces Studio-authoritative region discovery.
/// </summary>
public sealed class PreCheckService : IPreCheckService
{
    private readonly IUpdateJobRepository _jobRepo;
    private readonly IPreCheckRepository _preCheckRepo;
    private readonly IWorkflowConfigurationRepository _configRepo;
    private readonly IApprovalService _approvalService;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;
    private readonly IWorkflowNotificationPublisher _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public PreCheckService(
        IUpdateJobRepository jobRepo,
        IPreCheckRepository preCheckRepo,
        IWorkflowConfigurationRepository configRepo,
        IApprovalService approvalService,
        ICurrentUserService currentUser,
        IAuditService audit,
        IWorkflowNotificationPublisher notifications,
        IUnitOfWork unitOfWork)
    {
        _jobRepo = jobRepo;
        _preCheckRepo = preCheckRepo;
        _configRepo = configRepo;
        _approvalService = approvalService;
        _currentUser = currentUser;
        _audit = audit;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<PreCheckSummaryDto>> RecordAndEvaluateAsync(
        Guid updateJobId,
        StudioPreCheckObservation observation,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<PreCheckSummaryDto>.Failure("Update job not found.");
        }

        var actor = GetActor();
        var categoryRules = await LoadRegionCategoryRulesAsync(cancellationToken);
        var quarterOrder = await LoadQuarterOrderAsync(cancellationToken);

        // 1. Studio Version Verification (never invent an expected version)
        var expectedVersion = job.CustomerEnvironment?.ExpectedStudioVersion;
        var versionStatus = EvaluateVersion(
            observation.StudioVersionAccessible,
            observation.DetectedStudioVersion,
            expectedVersion);

        var versionEntity = new StudioVersionCheck
        {
            UpdateJobId = updateJobId,
            DetectedVersion = observation.DetectedStudioVersion,
            DetectedPatch = observation.DetectedStudioPatch,
            ExpectedVersion = expectedVersion,
            Status = versionStatus,
            Details = BuildVersionDetails(observation.StudioVersionAccessible, observation.DetectedStudioVersion, expectedVersion),
            CreatedBy = actor
        };

        // 2. ChemAdvisor Quarter Verification (data-driven quarter definitions)
        var chemStatus = EvaluateChemAdvisor(
            observation.ChemAdvisorAccessible,
            observation.DetectedChemAdvisorQuarter,
            job.RequestedQuarter,
            quarterOrder);

        var chemEntity = new ChemAdvisorCheck
        {
            UpdateJobId = updateJobId,
            DetectedQuarterRelease = observation.DetectedChemAdvisorQuarter,
            TicketTargetQuarter = job.RequestedQuarter,
            Status = chemStatus,
            Details = BuildChemDetails(observation.ChemAdvisorAccessible, observation.DetectedChemAdvisorQuarter, job.RequestedQuarter),
            CreatedBy = actor
        };

        // 3. Studio-Authoritative Region Discovery (separate Geographical from Global/Transportation/PCN/Japan)
        var discoveredEntities = new List<RegionDiscovery>();
        foreach (var entry in observation.SubformatEntries.Concat(observation.RuleGroupEntries))
        {
            var category = ClassifyRegion(entry, categoryRules);
            var isJapan = category == RegionCategory.Japan ||
                          entry.RegionCodeOrName.Contains("Japan", StringComparison.OrdinalIgnoreCase);

            discoveredEntities.Add(new RegionDiscovery
            {
                UpdateJobId = updateJobId,
                SourceScreen = entry.SourceScreen,
                RegionCodeOrName = entry.RegionCodeOrName.Trim(),
                Category = isJapan ? RegionCategory.Japan : category,
                IsJapan = isJapan,
                IsIncludedInStandardResync = !isJapan && category == RegionCategory.Geographical,
                IsConfirmedByEmployee = false,
                Notes = entry.Notes,
                CreatedBy = actor
            });
        }

        var uniqueGeoCount = discoveredEntities
            .Where(r => r.Category == RegionCategory.Geographical)
            .Select(r => r.RegionCodeOrName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        var hasUnclassified = discoveredEntities.Any(r => r.Category == RegionCategory.Unclassified);
        var hasRegionMismatch = job.ExpectedRegionCount.HasValue && job.ExpectedRegionCount.Value != uniqueGeoCount;

        var japanDetected = discoveredEntities.Any(r => r.IsJapan);
        var transportDetected = discoveredEntities.Any(r => r.Category == RegionCategory.Transportation);
        var pcnDetected = discoveredEntities.Any(r => r.Category == RegionCategory.Pcn);

        var regionCountStatus = !observation.SubformatScreenAccessible
            ? CheckStatus.NotVerified
            : !job.ExpectedRegionCount.HasValue
                ? CheckStatus.PendingReview
                : hasRegionMismatch
                    ? CheckStatus.Mismatch
                    : CheckStatus.Match;

        var checks = new List<PreCheckResult>
        {
            new()
            {
                UpdateJobId = updateJobId,
                CheckCategory = "StudioVersion",
                CheckName = "About -> Version",
                ExpectedValue = expectedVersion,
                DetectedValue = string.IsNullOrWhiteSpace(observation.DetectedStudioPatch)
                    ? observation.DetectedStudioVersion
                    : $"{observation.DetectedStudioVersion} ({observation.DetectedStudioPatch})",
                Status = versionStatus,
                RequiresEmployeeAction = versionStatus != CheckStatus.Match,
                Remarks = versionEntity.Details,
                CreatedBy = actor
            },
            new()
            {
                UpdateJobId = updateJobId,
                CheckCategory = "ChemAdvisor",
                CheckName = "RegLoader/Browser Quarter",
                ExpectedValue = job.RequestedQuarter,
                DetectedValue = observation.DetectedChemAdvisorQuarter,
                Status = chemStatus,
                RequiresEmployeeAction = chemStatus != CheckStatus.Match,
                Remarks = chemEntity.Details,
                CreatedBy = actor
            },
            new()
            {
                UpdateJobId = updateJobId,
                CheckCategory = "RegionDiscovery",
                CheckName = "Geographical Region Count (Studio vs Ticket)",
                ExpectedValue = job.ExpectedRegionCount?.ToString(),
                DetectedValue = uniqueGeoCount.ToString(),
                Status = regionCountStatus,
                RequiresEmployeeAction = regionCountStatus != CheckStatus.Match || hasUnclassified,
                Remarks = hasRegionMismatch
                    ? $"Region mismatch: Ticket expected {job.ExpectedRegionCount}, Studio detected {uniqueGeoCount} geographical region(s)."
                    : "Region counts reconciled from Customer Studio.",
                CreatedBy = actor
            },
            new()
            {
                UpdateJobId = updateJobId,
                CheckCategory = "SpecialWorkflow",
                CheckName = "Japan Detection",
                DetectedValue = japanDetected ? "Detected (Excluded from standard loop)" : "Not detected",
                Status = !observation.SubformatScreenAccessible && !observation.RuleGroupScreenAccessible
                    ? CheckStatus.NotVerified
                    : japanDetected ? CheckStatus.PendingReview : CheckStatus.NotApplicable,
                RequiresEmployeeAction = japanDetected,
                Remarks = japanDetected ? "NOT_PROCESSED — EXPLICIT JAPAN INSTRUCTION REQUIRED unless authorized." : null,
                CreatedBy = actor
            },
            new()
            {
                UpdateJobId = updateJobId,
                CheckCategory = "SpecialWorkflow",
                CheckName = "Transportation Detection",
                DetectedValue = transportDetected ? "Detected" : "Not detected",
                Status = !observation.SubformatScreenAccessible && !observation.RuleGroupScreenAccessible
                    ? CheckStatus.NotVerified
                    : transportDetected ? CheckStatus.PendingReview : CheckStatus.NotApplicable,
                RequiresEmployeeAction = transportDetected,
                CreatedBy = actor
            },
            new()
            {
                UpdateJobId = updateJobId,
                CheckCategory = "SpecialWorkflow",
                CheckName = "PCN Detection (Rule Group Dependency)",
                DetectedValue = pcnDetected ? "Detected — Defer PCN Subformat until after Rule Group" : "Not detected",
                Status = !observation.SubformatScreenAccessible && !observation.RuleGroupScreenAccessible
                    ? CheckStatus.NotVerified
                    : pcnDetected ? CheckStatus.PendingReview : CheckStatus.NotApplicable,
                RequiresEmployeeAction = pcnDetected,
                Remarks = pcnDetected ? "PCN Subformat must be deferred until Rule Group resync completes." : null,
                CreatedBy = actor
            }
        };

        await _preCheckRepo.ReplacePreCheckDataAsync(
            updateJobId, versionEntity, chemEntity, discoveredEntities, checks, cancellationToken);

        var targetJobStatus = hasRegionMismatch
            ? JobStatus.PausedRegionMismatch
            : JobStatus.PausedPreCheckApproval;

        if (JobStateMachine.CanTransition(job.Status, targetJobStatus))
        {
            job.Status = targetJobStatus;
        }
        else if (job.Status != targetJobStatus)
        {
            job.Status = targetJobStatus;
        }

        job.StatusReason = hasRegionMismatch
            ? $"Paused: Detected {uniqueGeoCount} geographical region(s) in Studio vs {job.ExpectedRegionCount} expected in ticket."
            : "Pre-Check completed; employee review and approval required before Template Backup.";
        job.ModifiedBy = actor;
        job.ModifiedAtUtc = DateTimeOffset.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (hasRegionMismatch)
        {
            await _approvalService.RequestApprovalAsync(
                updateJobId,
                null,
                ApprovalType.RegionCountMismatch,
                "Region Count Mismatch Detected",
                $"Ticket expected {job.ExpectedRegionCount} regions, but Customer Studio reported {uniqueGeoCount} geographical regions.",
                "Subformat/RuleGroup Discovery",
                cancellationToken);
        }

        await _approvalService.RequestApprovalAsync(
            updateJobId,
            null,
            ApprovalType.PreCheckCompletion,
            "Pre-Check Approval Required",
            "Review Studio version, ChemAdvisor quarter, discovered regions, and special categories before proceeding to backup.",
            job.JobReferenceNumber,
            cancellationToken);

        await _audit.RecordAsync(
            updateJobId,
            "PreCheckEvaluated",
            nameof(UpdateJob),
            updateJobId.ToString(),
            $"Pre-check completed with {uniqueGeoCount} geographical region(s). Mismatch={hasRegionMismatch}, PCN={pcnDetected}, Japan={japanDetected}.",
            cancellationToken: cancellationToken);

        await _notifications.PublishJobUpdateAsync(
            new WorkflowNotificationDto(
                updateJobId,
                job.JobReferenceNumber,
                "PreCheckCompleted",
                job.Status.ToString(),
                job.StatusReason,
                true,
                DateTimeOffset.UtcNow),
            cancellationToken);

        return await GetSummaryAsync(updateJobId, cancellationToken);
    }

    public async Task<Result<PreCheckSummaryDto>> GetSummaryAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<PreCheckSummaryDto>.Failure("Update job not found.");
        }

        var version = await _preCheckRepo.GetLatestVersionCheckAsync(updateJobId, cancellationToken);
        var chem = await _preCheckRepo.GetLatestChemAdvisorCheckAsync(updateJobId, cancellationToken);
        var regions = await _preCheckRepo.GetRegionDiscoveriesAsync(updateJobId, cancellationToken);
        var checks = await _preCheckRepo.GetPreCheckResultsAsync(updateJobId, cancellationToken);

        var geoCount = regions
            .Where(r => r.Category == RegionCategory.Geographical)
            .Select(r => r.RegionCodeOrName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        var hasMismatch = job.ExpectedRegionCount.HasValue && job.ExpectedRegionCount.Value != geoCount;
        var pcnDetected = regions.Any(r => r.Category == RegionCategory.Pcn);

        var japanStatus = checks.FirstOrDefault(c => c.CheckName.Contains("Japan", StringComparison.OrdinalIgnoreCase))?.Status ?? CheckStatus.NotVerified;
        var transportStatus = checks.FirstOrDefault(c => c.CheckName.Contains("Transportation", StringComparison.OrdinalIgnoreCase))?.Status ?? CheckStatus.NotVerified;
        var pcnStatus = checks.FirstOrDefault(c => c.CheckName.Contains("PCN", StringComparison.OrdinalIgnoreCase))?.Status ?? CheckStatus.NotVerified;

        var summary = new PreCheckSummaryDto(
            updateJobId,
            job.Status.ToString(),
            version is null ? null : new StudioVersionCheckDto(version.DetectedVersion, version.DetectedPatch, version.ExpectedVersion, version.Status, version.Details),
            chem is null ? null : new ChemAdvisorCheckDto(chem.DetectedQuarterRelease, chem.TicketTargetQuarter, chem.Status, chem.Details),
            job.ExpectedRegionCount,
            geoCount,
            hasMismatch,
            japanStatus,
            transportStatus,
            pcnStatus,
            pcnDetected,
            regions.Select(r => new RegionDiscoveryDto(
                r.Id, r.SourceScreen, r.RegionCodeOrName, r.Category, r.IsJapan, r.IsIncludedInStandardResync, r.IsConfirmedByEmployee, r.Notes)).ToList(),
            checks.Select(c => new PreCheckItemDto(
                c.Id, c.CheckCategory, c.CheckName, c.ExpectedValue, c.DetectedValue, c.Status, c.RequiresEmployeeAction, c.Remarks)).ToList(),
            job.Status is JobStatus.PausedPreCheckApproval or JobStatus.PausedRegionMismatch);

        return Result<PreCheckSummaryDto>.Success(summary);
    }

    public async Task<Result<PreCheckSummaryDto>> ConfirmRegionsAsync(
        Guid updateJobId,
        ConfirmRegionsRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<PreCheckSummaryDto>.Failure("Update job not found.");
        }

        var regions = await _preCheckRepo.GetRegionDiscoveriesAsync(updateJobId, cancellationToken);
        var overrideMap = request.Overrides.ToDictionary(o => o.RegionDiscoveryId);
        var actor = GetActor();

        foreach (var r in regions)
        {
            if (overrideMap.TryGetValue(r.Id, out var ov))
            {
                r.Category = ov.Category;
                r.IsJapan = ov.Category == RegionCategory.Japan;
                r.IsIncludedInStandardResync = !r.IsJapan && ov.Category == RegionCategory.Geographical;
                r.IsConfirmedByEmployee = ov.Confirm;
            }
            else
            {
                r.IsConfirmedByEmployee = true;
            }
            r.ModifiedBy = actor;
            r.ModifiedAtUtc = DateTimeOffset.UtcNow;
        }

        if (job.Status == JobStatus.PausedRegionMismatch)
        {
            job.Status = JobStatus.PausedPreCheckApproval;
            job.StatusReason = string.IsNullOrWhiteSpace(request.Remarks)
                ? "Region mismatch reviewed by employee; awaiting final Pre-Check approval."
                : $"Region mismatch confirmed ({request.Remarks.Trim()}). Awaiting Pre-Check approval.";
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _audit.RecordAsync(
            updateJobId,
            "RegionsConfirmed",
            nameof(RegionDiscovery),
            updateJobId.ToString(),
            $"Employee {actor} confirmed {regions.Count} Studio-discovered region entries.",
            cancellationToken: cancellationToken);

        return await GetSummaryAsync(updateJobId, cancellationToken);
    }

    public async Task<Result<PreCheckSummaryDto>> DecidePreCheckApprovalAsync(
        Guid updateJobId,
        PreCheckApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<PreCheckSummaryDto>.Failure("Update job not found.");
        }

        if (request.Decision == ApprovalDecision.Pending)
        {
            return Result<PreCheckSummaryDto>.Failure("Explicit approval decision is required.");
        }

        var pending = await _approvalService.ListPendingAsync(updateJobId, cancellationToken);
        foreach (var item in pending.Where(p => p.ApprovalType is ApprovalType.PreCheckCompletion or ApprovalType.RegionCountMismatch))
        {
            await _approvalService.DecideAsync(
                item.Id,
                new SubmitApprovalDecisionRequest(request.Decision, request.Remarks),
                cancellationToken);
        }

        var actor = GetActor();
        if (request.Decision == ApprovalDecision.Approved)
        {
            if (job.Status == JobStatus.PausedRegionMismatch)
            {
                job.Status = JobStatus.PausedPreCheckApproval;
            }
            if (JobStateMachine.CanTransition(job.Status, JobStatus.BackupRunning))
            {
                job.Status = JobStatus.BackupRunning;
            }
            job.StatusReason = "Pre-Check approved by employee; ready for Old Authoring Template Backup.";
        }
        else if (request.Decision == ApprovalDecision.Declined)
        {
            job.Status = JobStatus.Blocked;
            job.StatusReason = string.IsNullOrWhiteSpace(request.Remarks)
                ? "Pre-Check declined by employee."
                : $"Pre-Check declined: {request.Remarks.Trim()}";
        }
        else
        {
            job.Status = JobStatus.PausedPreCheckApproval;
            job.StatusReason = "Pre-Check paused by employee.";
        }

        job.ModifiedBy = actor;
        job.ModifiedAtUtc = DateTimeOffset.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifications.PublishJobUpdateAsync(
            new WorkflowNotificationDto(
                updateJobId,
                job.JobReferenceNumber,
                "PreCheckDecision",
                job.Status.ToString(),
                job.StatusReason ?? "Pre-Check decision recorded.",
                request.Decision != ApprovalDecision.Approved,
                DateTimeOffset.UtcNow),
            cancellationToken);

        return await GetSummaryAsync(updateJobId, cancellationToken);
    }

    private async Task<IReadOnlyList<RegionClassificationRule>> LoadRegionCategoryRulesAsync(CancellationToken cancellationToken)
    {
        var configs = await _configRepo.ListActiveAsync("RegionCategoryMappings", cancellationToken);
        var rules = new List<RegionClassificationRule>();

        foreach (var cfg in configs)
        {
            if (string.IsNullOrWhiteSpace(cfg.ConfigValueJson)) continue;
            try
            {
                var parsed = JsonSerializer.Deserialize<List<RegionClassificationRule>>(cfg.ConfigValueJson);
                if (parsed is not null)
                {
                    rules.AddRange(parsed);
                }
            }
            catch (JsonException)
            {
                // Ignore malformed config entries safely rather than crashing workflow.
            }
        }

        return rules;
    }

    private async Task<List<string>> LoadQuarterOrderAsync(CancellationToken cancellationToken)
    {
        var cfg = await _configRepo.GetByKeyAsync("QuarterDefinitions", "OrderedQuarters", cancellationToken);
        if (cfg is null || string.IsNullOrWhiteSpace(cfg.ConfigValueJson))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(cfg.ConfigValueJson) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static RegionCategory ClassifyRegion(
        DiscoveredRegionEntryInput entry,
        IReadOnlyList<RegionClassificationRule> configuredRules)
    {
        var name = entry.RegionCodeOrName.Trim();

        foreach (var rule in configuredRules)
        {
            var matched = rule.IsMatchExact
                ? name.Equals(rule.Pattern, StringComparison.OrdinalIgnoreCase)
                : name.Contains(rule.Pattern, StringComparison.OrdinalIgnoreCase);

            if (matched)
            {
                return rule.Category;
            }
        }

        if (name.Contains("Japan", StringComparison.OrdinalIgnoreCase))
        {
            return RegionCategory.Japan;
        }
        if (name.Contains("Global", StringComparison.OrdinalIgnoreCase))
        {
            return RegionCategory.Global;
        }
        if (name.Contains("Transport", StringComparison.OrdinalIgnoreCase))
        {
            return RegionCategory.Transportation;
        }
        if (name.Contains("PCN", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Poison Centre", StringComparison.OrdinalIgnoreCase))
        {
            return RegionCategory.Pcn;
        }

        return entry.SuggestedCategory ?? RegionCategory.Unclassified;
    }

    private static CheckStatus EvaluateVersion(bool accessible, string? detected, string? expected)
    {
        if (!accessible || string.IsNullOrWhiteSpace(detected))
        {
            return CheckStatus.NotVerified;
        }
        if (string.IsNullOrWhiteSpace(expected))
        {
            return CheckStatus.NotVerified;
        }

        return detected.Trim().Equals(expected.Trim(), StringComparison.OrdinalIgnoreCase)
            ? CheckStatus.Match
            : CheckStatus.Mismatch;
    }

    private static CheckStatus EvaluateChemAdvisor(
        bool accessible,
        string? detectedQuarter,
        string? targetQuarter,
        IReadOnlyList<string> orderedQuarters)
    {
        if (!accessible || string.IsNullOrWhiteSpace(detectedQuarter) || string.IsNullOrWhiteSpace(targetQuarter))
        {
            return CheckStatus.NotVerified;
        }

        if (detectedQuarter.Trim().Equals(targetQuarter.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return CheckStatus.Match;
        }

        if (orderedQuarters.Count > 0)
        {
            var detectedIdx = FindIndexIgnoreCase(orderedQuarters, detectedQuarter.Trim());
            var targetIdx = FindIndexIgnoreCase(orderedQuarters, targetQuarter.Trim());
            if (detectedIdx >= 0 && targetIdx >= 0)
            {
                return detectedIdx >= targetIdx ? CheckStatus.Match : CheckStatus.Mismatch;
            }
        }

        return CheckStatus.Mismatch;
    }

    private static int FindIndexIgnoreCase(IReadOnlyList<string> items, string target)
    {
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i].Equals(target, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return -1;
    }

    private static string BuildVersionDetails(bool accessible, string? detected, string? expected)
    {
        if (!accessible) return "About -> Version screen was inaccessible or unconfigured.";
        if (string.IsNullOrWhiteSpace(expected)) return $"Detected '{detected}'; no expected Studio version configured to compare against.";
        return $"Detected '{detected}' vs Expected '{expected}'.";
    }

    private static string BuildChemDetails(bool accessible, string? detected, string? target)
    {
        if (!accessible) return "Authoring -> RegLoader/Browser was inaccessible or unconfigured.";
        if (string.IsNullOrWhiteSpace(target)) return $"Detected '{detected}'; ticket requested quarter is empty.";
        return $"Studio quarter '{detected}' vs Ticket quarter '{target}'.";
    }

    private string GetActor() =>
        string.IsNullOrWhiteSpace(_currentUser.UserName) ? "system" : _currentUser.UserName;
}
