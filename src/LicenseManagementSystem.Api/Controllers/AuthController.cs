using LicenseManagementSystem.Api.Data;
using LicenseManagementSystem.Api.DTOs;
using LicenseManagementSystem.Api.Entities;
using LicenseManagementSystem.Api.Services;
using LicenseManagementSystem.Api.Validation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LicenseManagementSystem.Api.Controllers;

[ApiController]
[Route("api")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IConfiguration _config;
    private readonly ApplicationDbContext _db;
    private readonly IAuditService _audit;

    public AuthController(IAuthService auth, IConfiguration config, ApplicationDbContext db, IAuditService audit)
    {
        _auth = auth;
        _config = config;
        _db = db;
        _audit = audit;
    }

    [HttpPost("admin/login")]
    public async Task<IActionResult> AdminLogin([FromBody] AdminLoginRequest req)
    {
        var (user, error) = await _auth.ValidateAdminAsync(req.Email, req.Password);
        if (user == null)
        {
            await _audit.LogAsync("anonymous", null, "AdminLoginFailed", null, null, req.Email);
            return Unauthorized(new ErrorResponse(false, error ?? "Invalid credentials"));
        }
        await _audit.LogAsync("admin", user.Id, "AdminLogin");
        var expiry = int.Parse(_config["Jwt:ExpiryMinutes"] ?? "60");
        var token = _auth.GenerateJwt(user, null);
        return Ok(new AdminLoginResponse(true, token, user.Email, expiry * 60));
    }

    [HttpPost("customer/login")]
    public async Task<IActionResult> CustomerLogin([FromBody] CustomerLoginRequest req)
    {
        var (user, customer, error) = await _auth.ValidateCustomerAsync(req.Email, req.Password);
        if (user == null || customer == null)
        {
            await _audit.LogAsync("anonymous", null, "CustomerLoginFailed", null, null, req.Email);
            return Unauthorized(new ErrorResponse(false, error ?? "Invalid credentials"));
        }
        await _audit.LogAsync("customer", customer.Id, "CustomerLogin");
        var expiry = int.Parse(_config["Jwt:ExpiryMinutes"] ?? "60");
        var token = _auth.GenerateJwt(user, customer);
        return Ok(new CustomerLoginResponse(true, token, customer.Name, customer.Phone, expiry * 60));
    }

    [HttpPost("customer/signup")]
    public async Task<IActionResult> CustomerSignup([FromBody] CustomerSignupRequest req)
    {
        var nameErr = InputValidation.ValidateName(req.Name);
        if (nameErr != null) return BadRequest(new ErrorResponse(false, nameErr));
        var emailErr = InputValidation.ValidateEmail(req.Email);
        if (emailErr != null) return BadRequest(new ErrorResponse(false, emailErr));
        var pwdErr = InputValidation.ValidatePassword(req.Password);
        if (pwdErr != null) return BadRequest(new ErrorResponse(false, pwdErr));
        var phoneErr = InputValidation.ValidatePhone(req.Phone);
        if (phoneErr != null) return BadRequest(new ErrorResponse(false, phoneErr));
        var (user, customer, token, error) = await RegisterCustomerAsync(req.Name!.Trim(), req.Email!.Trim(), req.Password, string.IsNullOrWhiteSpace(req.Phone) ? null : req.Phone.Trim());
        if (error != null)
            return BadRequest(new ErrorResponse(false, error));
        await _audit.LogAsync("customer", customer!.Id, "CustomerSignup", "Customer", customer.Id, req.Email);
        var expiry = int.Parse(_config["Jwt:ExpiryMinutes"] ?? "60");
        return StatusCode(201, new CustomerSignupResponse(true, "Account created successfully", token, customer.Name, customer.Phone, expiry * 60));
    }

    private async Task<(User? User, Customer? Customer, string? Token, string? Error)> RegisterCustomerAsync(string name, string email, string password, string? phone)
    {
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return (null, null, null, "Email already registered");
        var user = new User
        {
            Email = email,
            PasswordHash = _auth.HashPassword(password),
            Role = "customer"
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        var customer = new Customer { UserId = user.Id, Name = name, Phone = string.IsNullOrWhiteSpace(phone) ? null : phone };
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        var token = _auth.GenerateJwt(user, customer);
        return (user, customer, token, null);
    }
}
