namespace GcsAutomation.IntegrationTests;

using GcsAutomation.Application;
using GcsAutomation.Application.Approvals;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.UpdateJobs;
using GcsAutomation.Domain.Audit;
using GcsAutomation.Infrastructure;
using GcsAutomation.Infrastructure.Persistence;
using GcsAutomation.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public sealed class FoundationIntegrationTests
{
    [Fact]
    public void EfCore_Model_Contains_All_Normalized_Tables_Without_Secret_Columns()
    {
        var options = new DbContextOptionsBuilder<GcsDbContext>()
            .UseSqlServer("Server=localhost;Database=GcsModelCheck;Trusted_Connection=True;")
            .Options;

        using var db = new GcsDbContext(options);
        var tableNames = db.Model.GetEntityTypes()
            .Select(e => e.GetTableName())
            .Where(n => n is not null)
            .Distinct()
            .ToHashSet(StringComparer.Ordinal);

        var expectedTables = new[]
        {
            "Users", "Roles", "UserRoles", "Customers", "CustomerEnvironments",
            "UpdateJobs", "TicketDocuments", "TrackerDocuments", "RegionInstructionDocuments",
            "ExtractedTicketFields", "StudioSessions", "StudioVersionChecks", "ChemAdvisorChecks",
            "RegionDiscoveries", "PreCheckResults", "BackupRecords", "SubformatRecords",
            "RuleGroupRecords", "WorkflowSteps", "WorkflowApprovals", "ForceResyncApprovals",
            "ExecutionAttempts", "EvidenceFiles", "TrackerUpdates", "AuditEvents",
            "WorkflowConfigurations"
        };

        foreach (var table in expectedTables)
        {
            Assert.Contains(table, tableNames);
        }

        var forbiddenColumns = new[] { "Password", "Otp", "Cookie", "AuthToken", "SessionToken" };
        foreach (var entity in db.Model.GetEntityTypes())
        {
            foreach (var prop in entity.GetProperties())
            {
                Assert.DoesNotContain(
                    forbiddenColumns,
                    f => prop.Name.Contains(f, StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    [Fact]
    public void DependencyInjection_Resolves_Core_Application_And_Infrastructure_Services()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:GcsAutomationDb"] = "Server=localhost;Database=GcsDiTest;Trusted_Connection=True;"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplicationServices();
        services.AddInfrastructureServices(config);
        services.AddScoped<ICurrentUserService, TestCurrentUserService>();
        services.AddScoped<IWorkflowNotificationPublisher, TestNotificationPublisher>();

        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<GcsDbContext>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IUpdateJobService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IApprovalService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAuditService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IVolatileCredentialStore>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ISecretRedactor>());
    }

    [Fact]
    public async Task GcsDbContext_Blocks_Modifying_Or_Deleting_AuditEvents()
    {
        var options = new DbContextOptionsBuilder<GcsDbContext>()
            .UseSqlServer("Server=localhost;Database=GcsAuditTest;Trusted_Connection=True;")
            .Options;

        await using var db = new GcsDbContext(options);
        var audit = new AuditEvent
        {
            CorrelationId = "corr-1",
            EventType = "TestEvent",
            ActorIdentity = "tester",
            EntityName = "UpdateJob",
            Summary = "Created"
        };

        db.Attach(audit);
        db.Entry(audit).State = EntityState.Modified;

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public void SecretRedactor_Scrubs_Passwords_Otps_Cookies_And_Tokens()
    {
        var redactor = new RegexSecretRedactor();
        var raw = "Login failed password=SuperSecret123 otp=654321 Authorization: Bearer eyJhbGciOiJIUzI1NiJ9 {\"token\":\"abc123\",\"cookie\":\"sid=xyz\"}";

        var redacted = redactor.Redact(raw);

        Assert.DoesNotContain("SuperSecret123", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("654321", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("eyJhbGciOiJIUzI1NiJ9", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("abc123", redacted, StringComparison.Ordinal);
        Assert.Contains("[REDACTED]", redacted, StringComparison.Ordinal);
    }

    [Fact]
    public void VolatileCredentialStore_Protects_And_Clears_Credentials()
    {
        var provider = DataProtectionProvider.Create("GcsAutomation.IntegrationTests");
        var store = new InMemoryVolatileCredentialStore(provider);
        var jobId = Guid.NewGuid();

        store.Store(jobId, "studio.user", "TempPass!99", TimeSpan.FromMinutes(10));
        var loaded = store.Retrieve(jobId);

        Assert.NotNull(loaded);
        Assert.Equal("studio.user", loaded!.Username);
        Assert.Equal("TempPass!99", loaded.Password);

        store.Clear(jobId);
        Assert.Null(store.Retrieve(jobId));
    }

    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public string IdentityId => "test-user";
        public string UserName => "test.user";
        public IReadOnlyCollection<string> Roles => ["Operator"];
        public bool IsAuthenticated => true;
    }

    private sealed class TestNotificationPublisher : IWorkflowNotificationPublisher
    {
        public Task PublishJobUpdateAsync(
            GcsAutomation.Application.Common.Models.WorkflowNotificationDto notification,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
