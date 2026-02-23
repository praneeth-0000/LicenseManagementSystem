using System.Security.Claims;
using System.Text.Encodings.Web;
using LicenseManagementSystem.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace LicenseManagementSystem.Api.Authentication;

public class ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyAuthenticationOptions>
{
    private const string ApiKeyHeaderName = "X-API-Key";
    private readonly IApiKeyService _apiKeyService;

    public ApiKeyAuthenticationHandler(
        IOptionsMonitor<ApiKeyAuthenticationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IApiKeyService apiKeyService)
        : base(options, logger, encoder)
    {
        _apiKeyService = apiKeyService;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(ApiKeyHeaderName, out var keyValues) || string.IsNullOrWhiteSpace(keyValues))
            return AuthenticateResult.Fail("Missing or invalid API key");

        var apiKey = keyValues.ToString().Trim();
        var customer = await _apiKeyService.ValidateApiKeyAsync(apiKey);
        if (customer == null)
            return AuthenticateResult.Fail("Invalid or expired API key");

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, customer.UserId.ToString()),
            new Claim("CustomerId", customer.Id.ToString()),
            new Claim(ClaimTypes.Role, "customer")
        };
        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        return await Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

public class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
{
    public const string DefaultScheme = "ApiKey";
}
