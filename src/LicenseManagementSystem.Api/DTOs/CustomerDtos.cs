namespace LicenseManagementSystem.Api.DTOs;

public record CustomerDto(int Id, string Name, string Email, string? Phone, DateTime CreatedAt, DateTime UpdatedAt);
public record CustomerCreateRequest(string Name, string Email, string Phone);
public record CustomerUpdateRequest(string? Name, string? Phone);
public record CustomerListResponse(bool Success, List<CustomerDto> Customers, PaginationInfo? Pagination);
public record CustomerSingleResponse(bool Success, CustomerDto? Customer);
