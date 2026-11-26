namespace GcsAutomation.Infrastructure.StudioSessions;

using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.StudioSessions;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.UpdateJobs;
using Microsoft.Extensions.Configuration;

/// <summary>
/// Validates Customer Studio target URLs against company-approved allowlists while preventing SSRF,
/// metadata IP access, and DNS rebinding. Supports allowlisted internal/private Studio IP addresses.
/// </summary>
public sealed class StudioUrlValidator : IStudioUrlValidator
{
    private readonly IUpdateJobRepository _jobRepo;
    private readonly IWorkflowConfigurationRepository _configRepo;
    private readonly IConfiguration _configuration;
    private readonly Func<string, CancellationToken, Task<IPAddress[]>> _dnsResolver;

    public StudioUrlValidator(
        IUpdateJobRepository jobRepo,
        IWorkflowConfigurationRepository configRepo,
        IConfiguration configuration,
        Func<string, CancellationToken, Task<IPAddress[]>>? dnsResolver = null)
    {
        _jobRepo = jobRepo;
        _configRepo = configRepo;
        _configuration = configuration;
        _dnsResolver = dnsResolver ?? Dns.GetHostAddressesAsync;
    }

    public async Task<StudioUrlValidationResult> ValidateAsync(
        Guid updateJobId,
        string studioUrl,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(studioUrl) ||
            !Uri.TryCreate(studioUrl.Trim(), UriKind.Absolute, out var uri))
        {
            return new StudioUrlValidationResult(false, null, "Studio URL must be a valid absolute URI.");
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            return new StudioUrlValidationResult(false, null, "Embedded credentials in Studio URL are prohibited.");
        }

        var allowHttpForNonProd = _configuration.GetValue("StudioSecurity:AllowHttpForNonProd", false);
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        var isNonProd = job?.EnvironmentType == EnvironmentType.NonProduction;

        if (uri.Scheme != Uri.UriSchemeHttps && !(allowHttpForNonProd && isNonProd && uri.Scheme == Uri.UriSchemeHttp))
        {
            return new StudioUrlValidationResult(false, null, "Studio URL must use HTTPS.");
        }

        var allowedPatterns = await LoadAllowedHostPatternsAsync(job, cancellationToken);
        var rejectUnlisted = _configuration.GetValue("StudioSecurity:RejectUnlistedDestinations", true);

        if (rejectUnlisted && !MatchesAllowlist(uri.Host, allowedPatterns))
        {
            return new StudioUrlValidationResult(
                false,
                null,
                $"Host '{uri.Host}' is not in the company-approved Studio URL allowlist.");
        }

        // Connection-time DNS check against metadata / unspecified addresses (while permitting allowlisted RFC1918 private IPs).
        if (IPAddress.TryParse(uri.Host, out var literalIp))
        {
            if (IsBlockedInfrastructureAddress(literalIp))
            {
                return new StudioUrlValidationResult(false, null, "Target IP address is blocked by SSRF protection.");
            }
        }
        else
        {
            try
            {
                var addresses = await _dnsResolver(uri.Host, cancellationToken);
                if (addresses.Length == 0 || addresses.Any(IsBlockedInfrastructureAddress))
                {
                    return new StudioUrlValidationResult(false, null, "DNS resolution returned a blocked or empty address.");
                }
            }
            catch (SocketException)
            {
                return new StudioUrlValidationResult(false, null, $"Could not resolve Studio hostname '{uri.Host}'.");
            }
        }

        return new StudioUrlValidationResult(true, uri.ToString(), null);
    }

    private async Task<HashSet<string>> LoadAllowedHostPatternsAsync(
        UpdateJob? job,
        CancellationToken cancellationToken)
    {
        var patterns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var configPatterns = _configuration.GetSection("StudioSecurity:AllowedHostPatterns").Get<string[]>();
        if (configPatterns is not null)
        {
            foreach (var p in configPatterns.Where(x => !string.IsNullOrWhiteSpace(x)))
            {
                patterns.Add(p.Trim());
            }
        }

        if (job?.CustomerEnvironment is { IsAllowlisted: true } env &&
            Uri.TryCreate(env.StudioBaseUrl, UriKind.Absolute, out var envUri))
        {
            patterns.Add(envUri.Host);
        }

        var dbConfigs = await _configRepo.ListActiveAsync("StudioAllowlist", cancellationToken);
        foreach (var cfg in dbConfigs)
        {
            if (string.IsNullOrWhiteSpace(cfg.ConfigValueJson)) continue;
            try
            {
                var list = JsonSerializer.Deserialize<string[]>(cfg.ConfigValueJson);
                if (list is not null)
                {
                    foreach (var item in list.Where(x => !string.IsNullOrWhiteSpace(x)))
                    {
                        patterns.Add(item.Trim());
                    }
                }
            }
            catch (JsonException)
            {
                patterns.Add(cfg.ConfigValueJson.Trim('"'));
            }
        }

        return patterns;
    }

    private static bool MatchesAllowlist(string host, HashSet<string> patterns)
    {
        foreach (var pattern in patterns)
        {
            if (pattern.StartsWith("*.", StringComparison.Ordinal))
            {
                var suffix = pattern[1..]; // ".domain"
                if (host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && host.Length > suffix.Length)
                {
                    return true;
                }
            }
            else if (host.Equals(pattern, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsBlockedInfrastructureAddress(IPAddress ip)
    {
        if (ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any) || ip.Equals(IPAddress.None))
        {
            return true;
        }

        if (ip.IsIPv4MappedToIPv6)
        {
            ip = ip.MapToIPv4();
        }

        var bytes = ip.GetAddressBytes();
        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            // Link-local / cloud metadata range 169.254.0.0/16 and 0.0.0.0/8
            if (bytes[0] == 0 || (bytes[0] == 169 && bytes[1] == 254))
            {
                return true;
            }
        }
        else if (ip.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (ip.IsIPv6LinkLocal)
            {
                return true;
            }
        }

        return false;
    }
}
