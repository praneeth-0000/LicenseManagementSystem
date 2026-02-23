using LicenseManagementSystem.Api.DTOs;

namespace LicenseManagementSystem.Api.Services;

public interface ISubscriptionService
{
    Task<CustomerSubscriptionResponse> GetCurrentSubscriptionAsync(int customerId);
    Task<(SubscriptionCreateResponse? Response, string? Error)> RequestSubscriptionAsync(int customerId, string sku);
    Task<(DeactivateResponse? Response, string? Error)> DeactivateCurrentAsync(int customerId);
    Task<SubscriptionHistoryResponse> GetHistoryAsync(int customerId, int page, int limit, string sort);
    Task<SubscriptionListResponse> ListAllAsync(int page, int limit, string? status);
    Task<string?> ApproveAsync(int subscriptionId);
    Task<string?> RejectAsync(int subscriptionId);
    Task<string?> AssignSubscriptionAsync(int customerId, int packId);
    Task<string?> UnassignAsync(int customerId, int subscriptionId);
    Task<string?> ReactivateAsync(int customerId);
}
