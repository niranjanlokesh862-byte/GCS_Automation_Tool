namespace GcsAutomation.ArchitectureTests;

using System.Reflection;
using GcsAutomation.Application.UpdateJobs;
using GcsAutomation.Domain.Common;
using GcsAutomation.Infrastructure.Persistence;

public sealed class ArchitectureComplianceTests
{
    private static readonly Assembly DomainAssembly = typeof(BaseEntity).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(UpdateJobService).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(GcsDbContext).Assembly;

    [Fact]
    public void Domain_Should_Not_Depend_On_Application_Infrastructure_WebApi_Or_EfCore()
    {
        var referenced = DomainAssembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

        Assert.DoesNotContain(referenced, r => r.StartsWith("GcsAutomation.Application", StringComparison.Ordinal));
        Assert.DoesNotContain(referenced, r => r.StartsWith("GcsAutomation.Infrastructure", StringComparison.Ordinal));
        Assert.DoesNotContain(referenced, r => r.StartsWith("GcsAutomation.WebApi", StringComparison.Ordinal));
        Assert.DoesNotContain(referenced, r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referenced, r => r.StartsWith("Microsoft.Playwright", StringComparison.Ordinal));
    }

    [Fact]
    public void Application_Should_Not_Depend_On_Infrastructure_WebApi_Or_Playwright()
    {
        var referenced = ApplicationAssembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

        Assert.DoesNotContain(referenced, r => r.StartsWith("GcsAutomation.Infrastructure", StringComparison.Ordinal));
        Assert.DoesNotContain(referenced, r => r.StartsWith("GcsAutomation.WebApi", StringComparison.Ordinal));
        Assert.DoesNotContain(referenced, r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referenced, r => r.StartsWith("Microsoft.Playwright", StringComparison.Ordinal));
    }

    [Fact]
    public void Domain_Entities_Must_Never_Contain_Password_Otp_Cookie_Or_Token_Properties()
    {
        var forbiddenTokens = new[] { "Password", "Otp", "Passcode", "Cookie", "SessionToken", "AuthToken" };
        var entityTypes = DomainAssembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.Namespace?.StartsWith("GcsAutomation.Domain", StringComparison.Ordinal) == true);

        foreach (var type in entityTypes)
        {
            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                Assert.DoesNotContain(
                    forbiddenTokens,
                    forbidden => prop.Name.Contains(forbidden, StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    [Fact]
    public void Infrastructure_Should_Not_Reference_WebApi()
    {
        var referenced = InfrastructureAssembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();
        Assert.DoesNotContain(referenced, r => r.StartsWith("GcsAutomation.WebApi", StringComparison.Ordinal));
    }
}
