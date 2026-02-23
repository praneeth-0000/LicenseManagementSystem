using LicenseManagementSystem.Api.Data;
using LicenseManagementSystem.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace LicenseManagementSystem.Api.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _db;

    public DashboardService(ApplicationDbContext db) => _db = db;

    public async Task<DashboardResponse> GetDashboardAsync()
    {
        var totalCustomers = await _db.Customers.CountAsync(c => c.DeletedAt == null);
        var activeSubscriptions = await _db.Subscriptions.CountAsync(s => s.Status == "active" && s.ExpiresAt > DateTime.UtcNow);
        var pendingRequests = await _db.Subscriptions.CountAsync(s => s.Status == "requested");
        var totalRevenue = await _db.Subscriptions
            .Where(s => s.Status == "active" || s.Status == "inactive" || s.Status == "expired")
            .Include(s => s.Pack)
            .SumAsync(s => s.Pack.Price);

        var recent = await _db.Subscriptions
            .Include(s => s.Customer)
            .Include(s => s.Pack)
            .OrderByDescending(s => s.UpdatedAt)
            .Take(10)
            .Select(s => new DashboardActivity(
                s.Status == "active" ? "subscription_approved" : s.Status == "requested" ? "subscription_requested" : "subscription_updated",
                s.Customer.Name,
                s.Pack.Name,
                s.UpdatedAt))
            .ToListAsync();

        var data = new DashboardData(totalCustomers, activeSubscriptions, pendingRequests, totalRevenue, recent);
        return new DashboardResponse(true, data);
    }
}
