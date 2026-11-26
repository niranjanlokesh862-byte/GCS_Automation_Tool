namespace GcsAutomation.Domain.Customers;

using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.UpdateJobs;

public class Customer : AuditableEntity
{
    public string CustomerCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public CustomerClassification DefaultClassification { get; set; } = CustomerClassification.Unknown;
    public bool IsActive { get; set; } = true;

    public ICollection<CustomerEnvironment> Environments { get; set; } = new List<CustomerEnvironment>();
    public ICollection<UpdateJob> UpdateJobs { get; set; } = new List<UpdateJob>();
}

public class CustomerEnvironment : AuditableEntity
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public string EnvironmentName { get; set; } = string.Empty;
    public EnvironmentType EnvironmentType { get; set; }
    public string StudioBaseUrl { get; set; } = string.Empty;
    public bool IsAllowlisted { get; set; }
    public bool AllowConcurrentJobs { get; set; }
    public string? ExpectedStudioVersion { get; set; }
}
