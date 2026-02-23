namespace LicenseManagementSystem.Api.DTOs;

public record SubscriptionDto(
    int Id, int CustomerId, int PackId, string Status,
    string? PackName, string? PackSku, decimal? Price, int? ValidityMonths,
    DateTime? RequestedAt, DateTime? ApprovedAt, DateTime? AssignedAt, DateTime? ExpiresAt, DateTime? DeactivatedAt,
    DateTime CreatedAt, DateTime UpdatedAt);

public record SubscriptionRequest(string Sku);
public record SubscriptionPackInfo(string Name, string Sku, decimal Price, int ValidityMonths);
public record CustomerSubscriptionItem(int Id, SubscriptionPackInfo Pack, string Status, DateTime? AssignedAt, DateTime? ExpiresAt, bool IsValid);
public record CustomerSubscriptionResponse(bool Success, CustomerSubscriptionItem? Subscription);
public record SubscriptionHistoryItem(int Id, string PackName, string Status, DateTime? AssignedAt, DateTime? ExpiresAt);
public record SubscriptionHistoryResponse(bool Success, List<SubscriptionHistoryItem> History, PaginationInfo? Pagination);
public record SubscriptionCreateResponse(bool Success, string? Message, SubscriptionCreateItem? Subscription);
public record SubscriptionCreateItem(int Id, string Status, DateTime RequestedAt);
public record DeactivateResponse(bool Success, string? Message, DateTime? DeactivatedAt);
public record AssignSubscriptionRequest(int PackId);
public record SubscriptionListResponse(bool Success, List<SubscriptionDto> Subscriptions, PaginationInfo? Pagination);
