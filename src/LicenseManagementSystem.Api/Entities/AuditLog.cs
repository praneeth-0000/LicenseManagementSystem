namespace LicenseManagementSystem.Api.Entities;

public class AuditLog
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }
    public string ActorType { get; set; } = null!;  // "admin", "customer", "sdk", "anonymous"
    public int? ActorId { get; set; }                // User.Id or Customer.Id
    public string Action { get; set; } = null!;      // e.g. "AdminLogin", "CreateCustomer"
    public string? EntityType { get; set; }          // "Customer", "SubscriptionPack", "Subscription"
    public int? EntityId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
}
