using LicenseManagementSystem.Api.DTOs;
using LicenseManagementSystem.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManagementSystem.Api.Controllers;

[ApiController]
[Route("sdk/auth")]
public class SdkAuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IApiKeyService _apiKeyService;
    private readonly IConfiguration _config;
    private readonly Data.ApplicationDbContext _db;
    private readonly IAuditService _audit;

    public SdkAuthController(IAuthService auth, IApiKeyService apiKeyService, IConfiguration config, Data.ApplicationDbContext db, IAuditService audit)
    {
        _auth = auth;
        _apiKeyService = apiKeyService;
        _config = config;
        _db = db;
        _audit = audit;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] CustomerLoginRequest req)
    {
        var (user, customer, error) = await _auth.ValidateCustomerAsync(req.Email, req.Password);
        if (user == null || customer == null)
        {
            await _audit.LogAsync("anonymous", null, "SdkLoginFailed", null, null, req.Email);
            return Unauthorized(new ErrorResponse(false, error ?? "Invalid credentials"));
        }
        var (plainKey, _) = _apiKeyService.CreateApiKeyForCustomer(customer.Id);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("sdk", customer.Id, "SdkLogin");
        var expiry = int.Parse(_config["Jwt:ExpiryMinutes"] ?? "60");
        return Ok(new SDKAuthResponse(true, plainKey, _auth.GenerateJwt(user, customer), customer.Name, customer.Phone, expiry * 60));
    }
}
