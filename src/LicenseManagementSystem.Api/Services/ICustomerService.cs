using LicenseManagementSystem.Api.DTOs;
using LicenseManagementSystem.Api.Entities;

namespace LicenseManagementSystem.Api.Services;

public interface ICustomerService
{
    Task<(CustomerDto? Customer, string? Error)> CreateAsync(CustomerCreateRequest req);
    Task<CustomerListResponse> ListAsync(int page, int limit, string? search);
    Task<CustomerDto?> GetByIdAsync(int id);
    Task<(CustomerDto? Customer, string? Error)> UpdateAsync(int id, CustomerUpdateRequest req);
    Task<bool> SoftDeleteAsync(int id);
}
