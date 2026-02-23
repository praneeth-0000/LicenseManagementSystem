using LicenseManagementSystem.Api.Data;
using LicenseManagementSystem.Api.DTOs;
using LicenseManagementSystem.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace LicenseManagementSystem.Api.Services;

public class SubscriptionService : ISubscriptionService
{
    private readonly ApplicationDbContext _db;

    public SubscriptionService(ApplicationDbContext db) => _db = db;

    /// <summary>Marks active subscriptions with ExpiresAt in the past as expired (README: "Expired: Subscription validity period has ended").</summary>
    private async Task EnsureExpiredMarkedAsync()
    {
        var now = DateTime.UtcNow;
        await _db.Subscriptions
            .Where(s => s.Status == "active" && s.ExpiresAt != null && s.ExpiresAt < now)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "expired"));
    }

    public async Task<CustomerSubscriptionResponse> GetCurrentSubscriptionAsync(int customerId)
    {
        await EnsureExpiredMarkedAsync();
        var sub = await _db.Subscriptions
            .Include(s => s.Pack)
            .Where(s => s.CustomerId == customerId && (s.Status == "active" || s.Status == "approved"))
            .OrderByDescending(s => s.AssignedAt ?? s.ApprovedAt ?? s.RequestedAt)
            .FirstOrDefaultAsync();
        if (sub == null)
            return new CustomerSubscriptionResponse(true, null);
        var isValid = sub.Status == "active" && sub.ExpiresAt.HasValue && sub.ExpiresAt > DateTime.UtcNow;
        var item = new CustomerSubscriptionItem(
            sub.Id,
            new SubscriptionPackInfo(sub.Pack.Name, sub.Pack.Sku, sub.Pack.Price, sub.Pack.ValidityMonths),
            sub.Status,
            sub.AssignedAt,
            sub.ExpiresAt,
            isValid);
        return new CustomerSubscriptionResponse(true, item);
    }

    public async Task<(SubscriptionCreateResponse? Response, string? Error)> RequestSubscriptionAsync(int customerId, string sku)
    {
        var pack = await _db.SubscriptionPacks.FirstOrDefaultAsync(p => p.Sku == sku.Trim().ToLowerInvariant() && p.DeletedAt == null);
        if (pack == null) return (null, "Pack not found");
        // One subscription at a time: no new request if customer has requested, approved, or active (non-expired)
        var hasPendingOrActive = await _db.Subscriptions.AnyAsync(s =>
            s.CustomerId == customerId &&
            (s.Status == "requested" || s.Status == "approved" || (s.Status == "active" && s.ExpiresAt > DateTime.UtcNow)));
        if (hasPendingOrActive)
            return (null, "You already have a subscription in progress or active. Only one subscription at a time is allowed.");
        var sub = new Subscription { CustomerId = customerId, PackId = pack.Id, Status = "requested" };
        _db.Subscriptions.Add(sub);
        await _db.SaveChangesAsync();
        return (new SubscriptionCreateResponse(true, "Subscription request submitted successfully",
            new SubscriptionCreateItem(sub.Id, sub.Status, sub.RequestedAt)), null);
    }

    public async Task<(DeactivateResponse? Response, string? Error)> DeactivateCurrentAsync(int customerId)
    {
        var sub = await _db.Subscriptions
            .FirstOrDefaultAsync(s => s.CustomerId == customerId && s.Status == "active");
        if (sub == null) return (null, "No active subscription found");
        sub.Status = "inactive";
        sub.DeactivatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (new DeactivateResponse(true, "Subscription deactivated successfully", sub.DeactivatedAt), null);
    }

    public async Task<SubscriptionHistoryResponse> GetHistoryAsync(int customerId, int page, int limit, string sort)
    {
        await EnsureExpiredMarkedAsync();
        var q = _db.Subscriptions.Include(s => s.Pack).Where(s => s.CustomerId == customerId);
        var total = await q.CountAsync();
        var sortKey = (sort ?? "date_desc").Trim().ToLowerInvariant();
        var ordered = sortKey switch
        {
            "date_asc" or "asc" => q.OrderBy(s => s.CreatedAt).ThenBy(s => s.Id),
            "status" or "status_asc" => q.OrderBy(s => s.Status).ThenByDescending(s => s.CreatedAt),
            "status_desc" => q.OrderByDescending(s => s.Status).ThenByDescending(s => s.CreatedAt),
            "expires_asc" => q.OrderBy(s => s.ExpiresAt ?? DateTime.MaxValue).ThenByDescending(s => s.CreatedAt),
            "expires_desc" => q.OrderByDescending(s => s.ExpiresAt ?? DateTime.MinValue).ThenByDescending(s => s.CreatedAt),
            _ => q.OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id)
        };
        var list = await ordered
            .Skip((page - 1) * limit)
            .Take(limit)
            .Select(s => new SubscriptionHistoryItem(s.Id, s.Pack.Name, s.Status, s.AssignedAt, s.ExpiresAt))
            .ToListAsync();
        return new SubscriptionHistoryResponse(true, list, new PaginationInfo(page, limit, total));
    }

    public async Task<SubscriptionListResponse> ListAllAsync(int page, int limit, string? status)
    {
        await EnsureExpiredMarkedAsync();
        var q = _db.Subscriptions.Include(s => s.Pack).Include(s => s.Customer).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(s => s.Status == status);
        var total = await q.CountAsync();
        var list = await q
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * limit)
            .Take(limit)
            .Select(s => new SubscriptionDto(
                s.Id, s.CustomerId, s.PackId, s.Status,
                s.Pack.Name, s.Pack.Sku, s.Pack.Price, s.Pack.ValidityMonths,
                s.RequestedAt, s.ApprovedAt, s.AssignedAt, s.ExpiresAt, s.DeactivatedAt,
                s.CreatedAt, s.UpdatedAt))
            .ToListAsync();
        return new SubscriptionListResponse(true, list, new PaginationInfo(page, limit, total));
    }

    public async Task<string?> ApproveAsync(int subscriptionId)
    {
        var sub = await _db.Subscriptions.Include(s => s.Pack).FirstOrDefaultAsync(s => s.Id == subscriptionId);
        if (sub == null) return "Subscription not found";
        if (sub.Status != "requested") return "Subscription is not in requested state";
        // One subscription at a time: do not approve if customer already has another approved or active
        var hasOtherApprovedOrActive = await _db.Subscriptions.AnyAsync(s =>
            s.CustomerId == sub.CustomerId && s.Id != subscriptionId &&
            (s.Status == "approved" || (s.Status == "active" && s.ExpiresAt > DateTime.UtcNow)));
        if (hasOtherApprovedOrActive)
            return "Customer already has an approved or active subscription. Only one subscription per customer at a time.";
        sub.Status = "approved";
        sub.ApprovedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<string?> RejectAsync(int subscriptionId)
    {
        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.Id == subscriptionId);
        if (sub == null) return "Subscription not found";
        if (sub.Status != "requested") return "Subscription is not in requested state";
        sub.Status = "rejected";
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<string?> AssignSubscriptionAsync(int customerId, int packId)
    {
        await EnsureExpiredMarkedAsync();
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == customerId && c.DeletedAt == null);
        if (customer == null) return "Customer not found";
        var pack = await _db.SubscriptionPacks.FirstOrDefaultAsync(p => p.Id == packId && p.DeletedAt == null);
        if (pack == null) return "Pack not found";
        var hasActive = await _db.Subscriptions.AnyAsync(s => s.CustomerId == customerId && s.Status == "active" && s.ExpiresAt > DateTime.UtcNow);
        if (hasActive) return "Customer already has an active subscription";
        var approved = await _db.Subscriptions.FirstOrDefaultAsync(s => s.CustomerId == customerId && s.PackId == packId && s.Status == "approved");
        Subscription sub;
        if (approved != null)
        {
            sub = approved;
            sub.AssignedAt = DateTime.UtcNow;
            sub.ExpiresAt = DateTime.UtcNow.AddMonths(pack.ValidityMonths);
            sub.Status = "active";
        }
        else
        {
            sub = new Subscription
            {
                CustomerId = customerId,
                PackId = packId,
                Status = "active",
                AssignedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMonths(pack.ValidityMonths)
            };
            _db.Subscriptions.Add(sub);
        }
        await _db.SaveChangesAsync();
        return null;
    }

    /// <summary>Reactivate the most recently deactivated inactive subscription (README: Inactive → Active if within validity). Only one active at a time.</summary>
    public async Task<string?> ReactivateAsync(int customerId)
    {
        var hasActive = await _db.Subscriptions.AnyAsync(s => s.CustomerId == customerId && s.Status == "active" && s.ExpiresAt > DateTime.UtcNow);
        if (hasActive) return "Customer already has an active subscription";
        var sub = await _db.Subscriptions
            .Where(s => s.CustomerId == customerId && s.Status == "inactive" && s.ExpiresAt != null && s.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(s => s.DeactivatedAt ?? DateTime.MinValue)
            .FirstOrDefaultAsync();
        if (sub == null) return "No inactive subscription found that is still within validity period";
        sub.Status = "active";
        sub.DeactivatedAt = null;
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<string?> UnassignAsync(int customerId, int subscriptionId)
    {
        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.Id == subscriptionId && s.CustomerId == customerId);
        if (sub == null) return "Subscription not found";
        sub.Status = "inactive";
        sub.DeactivatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return null;
    }
}
