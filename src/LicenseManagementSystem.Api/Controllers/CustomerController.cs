using System.Security.Claims;
using LicenseManagementSystem.Api.DTOs;
using LicenseManagementSystem.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManagementSystem.Api.Controllers;

[ApiController]
[Route("api/v1/customer")]
[Authorize(Roles = "customer")]
public class CustomerController : ControllerBase
{
    private readonly ISubscriptionService _subscriptions;
    private readonly ISubscriptionPackService _packs;
    private readonly IAuditService _audit;

    public CustomerController(ISubscriptionService subscriptions, ISubscriptionPackService packs, IAuditService audit)
    {
        _subscriptions = subscriptions;
        _packs = packs;
        _audit = audit;
    }

    private int CustomerId => int.Parse(User.FindFirstValue("CustomerId") ?? "0");

    [HttpGet("subscription-packs")]
    public async Task<ActionResult<SubscriptionPackListResponse>> ListPacks([FromQuery] int page = 1, [FromQuery] int limit = 50) =>
        Ok(await _packs.ListAsync(page, limit));

    [HttpGet("subscription")]
    public async Task<ActionResult<CustomerSubscriptionResponse>> GetCurrentSubscription()
    {
        var result = await _subscriptions.GetCurrentSubscriptionAsync(CustomerId);
        if (result.Subscription == null)
            return NotFound(new ErrorResponse(false, "No active subscription found"));
        return Ok(result);
    }

    [HttpPost("subscription")]
    public async Task<IActionResult> RequestSubscription([FromBody] SubscriptionRequest req)
    {
        var (response, error) = await _subscriptions.RequestSubscriptionAsync(CustomerId, req.Sku);
        if (error != null) return BadRequest(new ErrorResponse(false, error));
        if (response?.Subscription != null)
            await _audit.LogAsync("customer", CustomerId, "RequestSubscription", "Subscription", response.Subscription.Id, req.Sku);
        return StatusCode(201, response!);
    }

    [HttpDelete("subscription")]
    public async Task<IActionResult> DeactivateSubscription()
    {
        var (response, error) = await _subscriptions.DeactivateCurrentAsync(CustomerId);
        if (error != null) return NotFound(new ErrorResponse(false, error));
        await _audit.LogAsync("customer", CustomerId, "DeactivateSubscription", "Subscription");
        return Ok(response);
    }

    [HttpPost("subscription/reactivate")]
    public async Task<IActionResult> ReactivateSubscription()
    {
        var error = await _subscriptions.ReactivateAsync(CustomerId);
        if (error != null) return BadRequest(new ErrorResponse(false, error));
        await _audit.LogAsync("customer", CustomerId, "ReactivateSubscription", "Subscription");
        return Ok(new SuccessResponse(true, "Subscription reactivated successfully"));
    }

    [HttpGet("subscription-history")]
    public async Task<ActionResult<SubscriptionHistoryResponse>> GetHistory([FromQuery] int page = 1, [FromQuery] int limit = 10, [FromQuery] string sort = "desc") =>
        Ok(await _subscriptions.GetHistoryAsync(CustomerId, page, limit, sort));
}
