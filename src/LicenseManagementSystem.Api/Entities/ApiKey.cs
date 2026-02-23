namespace LicenseManagementSystem.Api.Entities;

public class ApiKey
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string KeyHash { get; set; } = string.Empty;
    public string KeyPrefix { get; set; } = string.Empty; // first 12 chars for display
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }

    public Customer Customer { get; set; } = null!;
}
