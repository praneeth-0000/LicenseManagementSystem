using LicenseManagementSystem.Api.DTOs;
using LicenseManagementSystem.Api.Entities;

namespace LicenseManagementSystem.Api.Services;

public interface ISubscriptionPackService
{
    Task<SubscriptionPackDto?> CreateAsync(SubscriptionPackCreateRequest req);
    Task<SubscriptionPackListResponse> ListAsync(int page, int limit);
    Task<SubscriptionPackDto?> GetByIdAsync(int id);
    Task<SubscriptionPackDto?> GetBySkuAsync(string sku);
    Task<(SubscriptionPackDto? Pack, string? Error)> UpdateAsync(int id, SubscriptionPackUpdateRequest req);
    Task<bool> SoftDeleteAsync(int id);
}
