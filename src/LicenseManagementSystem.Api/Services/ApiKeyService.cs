using System.Security.Cryptography;
using LicenseManagementSystem.Api.Data;
using LicenseManagementSystem.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace LicenseManagementSystem.Api.Services;

public class ApiKeyService : IApiKeyService
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;

    public ApiKeyService(ApplicationDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public string GenerateKey()
    {
        var prefix = _config["ApiKey:Prefix"] ?? "sk-sdk-";
        var bytes = new byte[24];
        using (var rng = RandomNumberGenerator.Create())
            rng.GetBytes(bytes);
        return prefix + Convert.ToBase64String(bytes).Replace("+", "").Replace("/", "").TrimEnd('=')[..32];
    }

    public string HashKey(string key)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        var hash = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(key));
        return Convert.ToBase64String(hash);
    }

    public (string PlainKey, ApiKey Entity) CreateApiKeyForCustomer(int customerId)
    {
        var plainKey = GenerateKey();
        var keyHash = HashKey(plainKey);
        var prefix = plainKey.Length >= 12 ? plainKey[..12] : plainKey;
        var hours = int.TryParse(_config["ApiKey:ExpiryHours"], out var h) ? h : 24;
        var entity = new ApiKey
        {
            CustomerId = customerId,
            KeyHash = keyHash,
            KeyPrefix = prefix,
            ExpiresAt = DateTime.UtcNow.AddHours(hours)
        };
        _db.ApiKeys.Add(entity);
        return (plainKey, entity);
    }

    public async Task<Customer?> ValidateApiKeyAsync(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) return null;
        var hash = HashKey(apiKey);
        var key = await _db.ApiKeys
            .Include(k => k.Customer)
            .ThenInclude(c => c!.User)
            .FirstOrDefaultAsync(k => k.KeyHash == hash && k.ExpiresAt > DateTime.UtcNow);
        var customer = key?.Customer;
        if (customer?.DeletedAt != null) return null;
        return customer;
    }
}
