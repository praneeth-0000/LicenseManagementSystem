using LicenseManagementSystem.Api.DTOs;
using LicenseManagementSystem.Api.Entities;

namespace LicenseManagementSystem.Api.Services;

public interface IAuthService
{
    Task<(User? User, string? Error)> ValidateAdminAsync(string email, string password);
    Task<(User? User, Customer? Customer, string? Error)> ValidateCustomerAsync(string email, string password);
    string HashPassword(string password);
    bool VerifyPassword(string hash, string password);
    string GenerateJwt(User user, Customer? customer);
}
