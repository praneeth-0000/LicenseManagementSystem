using LicenseManagementSystem.Api.DTOs;

namespace LicenseManagementSystem.Api.Services;

public interface IDashboardService
{
    Task<DashboardResponse> GetDashboardAsync();
}
