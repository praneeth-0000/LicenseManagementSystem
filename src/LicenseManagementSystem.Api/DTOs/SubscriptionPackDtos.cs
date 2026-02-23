namespace LicenseManagementSystem.Api.DTOs;

public record SubscriptionPackDto(int Id, string Name, string? Description, string Sku, decimal Price, int ValidityMonths, DateTime CreatedAt, DateTime UpdatedAt);
public record SubscriptionPackCreateRequest(string Name, string Description, string Sku, decimal Price, int ValidityMonths);
public record SubscriptionPackUpdateRequest(string? Name, string? Description, string? Sku, decimal? Price, int? ValidityMonths);
public record SubscriptionPackListResponse(bool Success, List<SubscriptionPackDto> Packs, PaginationInfo? Pagination);
public record SubscriptionPackSingleResponse(bool Success, SubscriptionPackDto? Pack);
