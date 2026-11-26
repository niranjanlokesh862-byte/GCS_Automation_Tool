namespace GcsAutomation.Infrastructure.Security;

using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

public static class ApplicationRoles
{
    public const string Operator = "Operator";
    public const string Reviewer = "Reviewer";
    public const string ProjectManager = "ProjectManager";
    public const string Administrator = "Administrator";
    public const string Auditor = "Auditor";
}

public sealed class CompanyAuthOptions : AuthenticationSchemeOptions
{
    public const string SectionName = "Authentication";
    public string Provider { get; set; } = "CompanyHeaderOrOidc";
    public bool AllowDevelopmentHeaderAuth { get; set; }
}

/// <summary>
/// Adapter scheme for company-approved internal identity headers (or Development fallback when explicitly enabled).
/// Fails closed in non-development if no trusted identity header is supplied.
/// </summary>
public sealed class CompanyAuthenticationHandler : AuthenticationHandler<CompanyAuthOptions>
{
    public const string SchemeName = "CompanyApprovedAuth";

    public CompanyAuthenticationHandler(
        IOptionsMonitor<CompanyAuthOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var userId = Request.Headers["X-Company-UserId"].FirstOrDefault();
        var userName = Request.Headers["X-Company-UserName"].FirstOrDefault();
        var rolesHeader = Request.Headers["X-Company-Roles"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(userId))
        {
            if (Options.AllowDevelopmentHeaderAuth)
            {
                userId = "dev-operator";
                userName = "dev.operator@internal";
                rolesHeader = $"{ApplicationRoles.Operator},{ApplicationRoles.Reviewer},{ApplicationRoles.Administrator}";
            }
            else
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new(ClaimTypes.Name, string.IsNullOrWhiteSpace(userName) ? userId : userName)
        };

        if (!string.IsNullOrWhiteSpace(rolesHeader))
        {
            foreach (var role in rolesHeader.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }
        }

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}
