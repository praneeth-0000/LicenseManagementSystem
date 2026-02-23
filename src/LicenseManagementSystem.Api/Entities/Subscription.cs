namespace LicenseManagementSystem.Api.Entities;

public class Subscription
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int PackId { get; set; }
    public string Status { get; set; } = "requested"; // requested, approved, active, inactive, expired
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAt { get; set; }
    public DateTime? AssignedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? DeactivatedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Customer Customer { get; set; } = null!;
    public SubscriptionPack Pack { get; set; } = null!;
}
