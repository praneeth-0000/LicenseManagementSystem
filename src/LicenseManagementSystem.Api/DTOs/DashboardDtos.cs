namespace LicenseManagementSystem.Api.DTOs;

public record DashboardActivity(string Type, string Customer, string Pack, DateTime Timestamp);
public record DashboardData(int TotalCustomers, int ActiveSubscriptions, int PendingRequests, decimal TotalRevenue, List<DashboardActivity> RecentActivities);
public record DashboardResponse(bool Success, DashboardData? Data);
