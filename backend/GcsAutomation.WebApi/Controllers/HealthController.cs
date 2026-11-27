namespace GcsAutomation.WebApi.Controllers;

using GcsAutomation.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public sealed class HealthController : ControllerBase
{
    private readonly GcsDbContext _db;

    public HealthController(GcsDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Get() => Ok(new
    {
        service = "GcsAutomation.WebApi",
        runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
        status = "Healthy",
        utcTimestamp = DateTimeOffset.UtcNow
    });

    [HttpGet("ready")]
    [AllowAnonymous]
    public async Task<IActionResult> Ready(CancellationToken cancellationToken)
    {
        var hasConnectionString = !string.IsNullOrWhiteSpace(_db.Database.GetConnectionString());
        var databaseReachable = false;

        if (hasConnectionString)
        {
            try
            {
                databaseReachable = await _db.Database.CanConnectAsync(cancellationToken);
            }
            catch
            {
                databaseReachable = false;
            }
        }

        var payload = new
        {
            service = "GcsAutomation.WebApi",
            status = databaseReachable ? "Ready" : "Degraded",
            databaseConfigured = hasConnectionString,
            databaseReachable,
            volatileCredentialStoreEnabled = true,
            runtimeLtsSupported = true,
            runtimeEosRiskAcknowledged = true,
            utcTimestamp = DateTimeOffset.UtcNow
        };

        return databaseReachable
            ? Ok(payload)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
    }
}
