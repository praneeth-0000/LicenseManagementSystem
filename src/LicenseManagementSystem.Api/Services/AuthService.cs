using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using LicenseManagementSystem.Api.Data;
using LicenseManagementSystem.Api.DTOs;
using LicenseManagementSystem.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace LicenseManagementSystem.Api.Services;

public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;

    public AuthService(ApplicationDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<(User? User, string? Error)> ValidateAdminAsync(string email, string password)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && u.Role == "admin");
        if (user == null || !VerifyPassword(user.PasswordHash, password))
            return (null, "Invalid credentials");
        return (user, null);
    }

    public async Task<(User? User, Customer? Customer, string? Error)> ValidateCustomerAsync(string email, string password)
    {
        var user = await _db.Users
            .Include(u => u.Customer)
            .FirstOrDefaultAsync(u => u.Email == email && u.Role == "customer");
        if (user == null || !VerifyPassword(user.PasswordHash, password))
            return (null, null, "Invalid credentials");
        var customer = user.Customer;
        if (customer?.DeletedAt != null)
            return (null, null, "Account is deactivated");
        return (user, customer, null);
    }

    public string HashPassword(string password)
    {
        using var sha = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password);
        var hash = sha.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }

    public bool VerifyPassword(string hash, string password)
    {
        // Allow plain-text stored value (e.g. seeded admin)
        if (string.Equals(hash, password, StringComparison.Ordinal))
            return true;
        var computed = HashPassword(password);
        return string.Equals(computed, hash, StringComparison.Ordinal);
    }

    public string GenerateJwt(User user, Customer? customer)
    {
        var key = _config["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key not set");
        var expiryMinutes = int.Parse(_config["Jwt:ExpiryMinutes"] ?? "60");
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };
        if (customer != null)
            claims.Add(new Claim("CustomerId", customer.Id.ToString()));

        var creds = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
