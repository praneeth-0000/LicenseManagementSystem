using LicenseManagementSystem.Api.Entities;

namespace LicenseManagementSystem.Api.Services;

public interface IApiKeyService
{
    string GenerateKey();
    string HashKey(string key);
    (string PlainKey, ApiKey Entity) CreateApiKeyForCustomer(int customerId);
    Task<Customer?> ValidateApiKeyAsync(string apiKey);
}
