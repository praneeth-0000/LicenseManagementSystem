using System.Security.Claims;
using LicenseManagementSystem.Api.DTOs;
using LicenseManagementSystem.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManagementSystem.Api.Controllers;

[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = "admin")]
public class AdminController : ControllerBase
{
    private readonly IDashboardService _dashboard;
    private readonly ICustomerService _customers;
    private readonly ISubscriptionPackService _packs;
    private readonly ISubscriptionService _subscriptions;
    private readonly IAuditService _audit;

    public AdminController(
        IDashboardService dashboard,
        ICustomerService customers,
        ISubscriptionPackService packs,
        ISubscriptionService subscriptions,
        IAuditService audit)
    {
        _dashboard = dashboard;
        _customers = customers;
        _packs = packs;
        _subscriptions = subscriptions;
        _audit = audit;
    }

    private int AdminUserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : 0;

    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardResponse>> GetDashboard() =>
        Ok(await _dashboard.GetDashboardAsync());

    [HttpGet("audit-log")]
    public async Task<ActionResult<AuditLogListResponse>> GetAuditLog([FromQuery] int page = 1, [FromQuery] int limit = 50, [FromQuery] string? action = null, [FromQuery] string? actorType = null) =>
        Ok(await _audit.ListAsync(page, limit, action, actorType));

    [HttpGet("customers")]
    public async Task<ActionResult<CustomerListResponse>> ListCustomers([FromQuery] int page = 1, [FromQuery] int limit = 10, [FromQuery] string? search = null) =>
        Ok(await _customers.ListAsync(page, limit, search));

    [HttpPost("customers")]
    public async Task<IActionResult> CreateCustomer([FromBody] CustomerCreateRequest req)
    {
        var (customer, error) = await _customers.CreateAsync(req);
        if (error != null) return BadRequest(new ErrorResponse(false, error));
        await _audit.LogAsync("admin", AdminUserId, "CreateCustomer", "Customer", customer!.Id, req.Email);
        return StatusCode(201, new { success = true, customer });
    }

    [HttpGet("customers/{customerId:int}")]
    public async Task<IActionResult> GetCustomer(int customerId)
    {
        var c = await _customers.GetByIdAsync(customerId);
        if (c == null) return NotFound(new ErrorResponse(false, "Customer not found"));
        return Ok(new CustomerSingleResponse(true, c));
    }

    [HttpPut("customers/{customerId:int}")]
    public async Task<IActionResult> UpdateCustomer(int customerId, [FromBody] CustomerUpdateRequest req)
    {
        var (customer, error) = await _customers.UpdateAsync(customerId, req);
        if (error != null) return NotFound(new ErrorResponse(false, error));
        await _audit.LogAsync("admin", AdminUserId, "UpdateCustomer", "Customer", customerId);
        return Ok(new CustomerSingleResponse(true, customer));
    }

    [HttpDelete("customers/{customerId:int}")]
    public async Task<IActionResult> DeleteCustomer(int customerId)
    {
        if (!await _customers.SoftDeleteAsync(customerId))
            return NotFound(new ErrorResponse(false, "Customer not found"));
        await _audit.LogAsync("admin", AdminUserId, "DeleteCustomer", "Customer", customerId);
        return Ok(new SuccessResponse(true, "Customer deleted successfully"));
    }

    [HttpGet("subscription-packs")]
    public async Task<ActionResult<SubscriptionPackListResponse>> ListPacks([FromQuery] int page = 1, [FromQuery] int limit = 10) =>
        Ok(await _packs.ListAsync(page, limit));

    [HttpPost("subscription-packs")]
    public async Task<IActionResult> CreatePack([FromBody] SubscriptionPackCreateRequest req)
    {
        var pack = await _packs.CreateAsync(req);
        if (pack == null) return BadRequest(new ErrorResponse(false, "SKU already exists"));
        await _audit.LogAsync("admin", AdminUserId, "CreatePack", "SubscriptionPack", pack.Id, req.Sku);
        return StatusCode(201, new { success = true, pack });
    }

    [HttpPut("subscription-packs/{packId:int}")]
    public async Task<IActionResult> UpdatePack(int packId, [FromBody] SubscriptionPackUpdateRequest req)
    {
        var (pack, error) = await _packs.UpdateAsync(packId, req);
        if (error != null) return NotFound(new ErrorResponse(false, error));
        await _audit.LogAsync("admin", AdminUserId, "UpdatePack", "SubscriptionPack", packId);
        return Ok(new SubscriptionPackSingleResponse(true, pack));
    }

    [HttpDelete("subscription-packs/{packId:int}")]
    public async Task<IActionResult> DeletePack(int packId)
    {
        if (!await _packs.SoftDeleteAsync(packId))
            return NotFound(new ErrorResponse(false, "Pack not found"));
        await _audit.LogAsync("admin", AdminUserId, "DeletePack", "SubscriptionPack", packId);
        return Ok(new SuccessResponse(true, "Subscription pack deleted successfully"));
    }

    [HttpGet("subscriptions")]
    public async Task<ActionResult<SubscriptionListResponse>> ListSubscriptions([FromQuery] int page = 1, [FromQuery] int limit = 10, [FromQuery] string? status = null) =>
        Ok(await _subscriptions.ListAllAsync(page, limit, status));

    [HttpPost("subscriptions/{subscriptionId:int}/approve")]
    public async Task<IActionResult> ApproveSubscription(int subscriptionId)
    {
        var error = await _subscriptions.ApproveAsync(subscriptionId);
        if (error != null) return BadRequest(new ErrorResponse(false, error));
        await _audit.LogAsync("admin", AdminUserId, "ApproveSubscription", "Subscription", subscriptionId);
        return Ok(new SuccessResponse(true, "Subscription approved successfully"));
    }

    [HttpPost("subscriptions/{subscriptionId:int}/reject")]
    public async Task<IActionResult> RejectSubscription(int subscriptionId)
    {
        var error = await _subscriptions.RejectAsync(subscriptionId);
        if (error != null) return BadRequest(new ErrorResponse(false, error));
        await _audit.LogAsync("admin", AdminUserId, "RejectSubscription", "Subscription", subscriptionId);
        return Ok(new SuccessResponse(true, "Subscription request rejected"));
    }

    [HttpPost("customers/{customerId:int}/assign-subscription")]
    public async Task<IActionResult> AssignSubscription(int customerId, [FromBody] AssignSubscriptionRequest req)
    {
        var error = await _subscriptions.AssignSubscriptionAsync(customerId, req.PackId);
        if (error != null) return BadRequest(new ErrorResponse(false, error));
        await _audit.LogAsync("admin", AdminUserId, "AssignSubscription", "Subscription", null, $"customerId={customerId}, packId={req.PackId}");
        return Ok(new SuccessResponse(true, "Subscription assigned successfully"));
    }

    [HttpDelete("customers/{customerId:int}/subscription/{subscriptionId:int}")]
    public async Task<IActionResult> UnassignSubscription(int customerId, int subscriptionId)
    {
        var error = await _subscriptions.UnassignAsync(customerId, subscriptionId);
        if (error != null) return NotFound(new ErrorResponse(false, error));
        await _audit.LogAsync("admin", AdminUserId, "UnassignSubscription", "Subscription", subscriptionId, $"customerId={customerId}");
        return Ok(new SuccessResponse(true, "Subscription unassigned successfully"));
    }
}
