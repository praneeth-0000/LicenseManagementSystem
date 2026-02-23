using LicenseManagementSystem.Api.Data;
using LicenseManagementSystem.Api.DTOs;
using LicenseManagementSystem.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace LicenseManagementSystem.Api.Services;

public class SubscriptionPackService : ISubscriptionPackService
{
    private readonly ApplicationDbContext _db;

    public SubscriptionPackService(ApplicationDbContext db) => _db = db;

    public async Task<SubscriptionPackDto?> CreateAsync(SubscriptionPackCreateRequest req)
    {
        if (await _db.SubscriptionPacks.AnyAsync(p => p.Sku == req.Sku && p.DeletedAt == null))
            return null;
        var pack = new SubscriptionPack
        {
            Name = req.Name,
            Description = req.Description,
            Sku = req.Sku.Trim().ToLowerInvariant(),
            Price = req.Price,
            ValidityMonths = Math.Clamp(req.ValidityMonths, 1, 12)
        };
        _db.SubscriptionPacks.Add(pack);
        await _db.SaveChangesAsync();
        return ToDto(pack);
    }

    public async Task<SubscriptionPackListResponse> ListAsync(int page, int limit)
    {
        var q = _db.SubscriptionPacks.Where(p => p.DeletedAt == null);
        var total = await q.CountAsync();
        var list = await q.OrderBy(p => p.Name).Skip((page - 1) * limit).Take(limit).Select(p => ToDto(p)).ToListAsync();
        return new SubscriptionPackListResponse(true, list, new PaginationInfo(page, limit, total));
    }

    public async Task<SubscriptionPackDto?> GetByIdAsync(int id)
    {
        var p = await _db.SubscriptionPacks.FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null);
        return p == null ? null : ToDto(p);
    }

    public async Task<SubscriptionPackDto?> GetBySkuAsync(string sku)
    {
        var p = await _db.SubscriptionPacks.FirstOrDefaultAsync(x => x.Sku == sku && x.DeletedAt == null);
        return p == null ? null : ToDto(p);
    }

    public async Task<(SubscriptionPackDto? Pack, string? Error)> UpdateAsync(int id, SubscriptionPackUpdateRequest req)
    {
        var p = await _db.SubscriptionPacks.FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null);
        if (p == null) return (null, "Pack not found");
        if (req.Name != null) p.Name = req.Name;
        if (req.Description != null) p.Description = req.Description;
        if (req.Sku != null) p.Sku = req.Sku.Trim().ToLowerInvariant();
        if (req.Price.HasValue) p.Price = req.Price.Value;
        if (req.ValidityMonths.HasValue) p.ValidityMonths = Math.Clamp(req.ValidityMonths.Value, 1, 12);
        await _db.SaveChangesAsync();
        return (ToDto(p), null);
    }

    public async Task<bool> SoftDeleteAsync(int id)
    {
        var p = await _db.SubscriptionPacks.FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null);
        if (p == null) return false;
        p.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    private static SubscriptionPackDto ToDto(SubscriptionPack p) =>
        new(p.Id, p.Name, p.Description, p.Sku, p.Price, p.ValidityMonths, p.CreatedAt, p.UpdatedAt);
}
