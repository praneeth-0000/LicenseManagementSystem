using System.Security.Claims;
using LicenseManagementSystem.Api.DTOs;
using LicenseManagementSystem.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManagementSystem.Api.Controllers;

[ApiController]
[Route("sdk/v1")]
[Authorize(AuthenticationSchemes = "ApiKey")]
public class SdkSubscriptionController : ControllerBase
{
    private readonly ISubscriptionService _subscriptions;
    private readonly IAuditService _audit;

    public SdkSubscriptionController(ISubscriptionService subscriptions, IAuditService audit)
    {
        _subscriptions = subscriptions;
        _audit = audit;
    }

    private int CustomerId => int.Parse(User.FindFirstValue("CustomerId") ?? "0");

    [HttpGet("subscription")]
    public async Task<IActionResult> GetCurrentSubscription()
    {
        var result = await _subscriptions.GetCurrentSubscriptionAsync(CustomerId);
        if (result.Subscription == null)
            return NotFound(new ErrorResponse(false, "No active subscription found"));
        var sub = result.Subscription;
        return Ok(new
        {
            success = true,
            subscription = new
            {
                id = sub.Id,
                pack_name = sub.Pack.Name,
                pack_sku = sub.Pack.Sku,
                price = sub.Pack.Price,
                status = sub.Status,
                assigned_at = sub.AssignedAt,
                expires_at = sub.ExpiresAt,
                is_valid = sub.IsValid
            }
        });
    }

    [HttpPost("subscription")]
    public async Task<IActionResult> RequestSubscription([FromBody] SdkSubscriptionRequest req)
    {
        var sku = req?.PackSku ?? "";
        var (response, error) = await _subscriptions.RequestSubscriptionAsync(CustomerId, sku);
        if (error != null) return BadRequest(new ErrorResponse(false, error));
        if (response?.Subscription != null)
            await _audit.LogAsync("sdk", CustomerId, "SdkRequestSubscription", "Subscription", response.Subscription.Id, sku);
        return StatusCode(201, response!);
    }

    [HttpDelete("subscription")]
    public async Task<IActionResult> DeactivateSubscription()
    {
        var (response, error) = await _subscriptions.DeactivateCurrentAsync(CustomerId);
        if (error != null) return NotFound(new ErrorResponse(false, error));
        await _audit.LogAsync("sdk", CustomerId, "SdkDeactivateSubscription", "Subscription");
        return Ok(response);
    }

    [HttpPost("subscription/reactivate")]
    public async Task<IActionResult> ReactivateSubscription()
    {
        var error = await _subscriptions.ReactivateAsync(CustomerId);
        if (error != null) return BadRequest(new ErrorResponse(false, error));
        await _audit.LogAsync("sdk", CustomerId, "SdkReactivateSubscription", "Subscription");
        return Ok(new { success = true, message = "Subscription reactivated successfully" });
    }

    [HttpGet("subscription-history")]
    public async Task<ActionResult<SubscriptionHistoryResponse>> GetHistory([FromQuery] int page = 1, [FromQuery] int limit = 10, [FromQuery] string sort = "desc") =>
        Ok(await _subscriptions.GetHistoryAsync(CustomerId, page, limit, sort));
}

public record SdkSubscriptionRequest(string PackSku);
