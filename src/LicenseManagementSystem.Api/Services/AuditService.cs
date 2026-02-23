using LicenseManagementSystem.Api.Data;
using LicenseManagementSystem.Api.DTOs;
using LicenseManagementSystem.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace LicenseManagementSystem.Api.Services;

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditService(ApplicationDbContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task LogAsync(string actorType, int? actorId, string action, string? entityType = null, int? entityId = null, string? details = null)
    {
        var ip = GetClientIp();
        var log = new AuditLog
        {
            Timestamp = DateTime.UtcNow,
            ActorType = actorType,
            ActorId = actorId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Details = details != null && details.Length > 2000 ? details[..2000] : details,
            IpAddress = ip
        };
        _db.AuditLogs.Add(log);
        await _db.SaveChangesAsync();
    }

    public async Task<AuditLogListResponse> ListAsync(int page, int limit, string? action = null, string? actorType = null)
    {
        var q = _db.AuditLogs.AsNoTracking().OrderByDescending(x => x.Timestamp).AsQueryable();
        if (!string.IsNullOrWhiteSpace(action))
            q = q.Where(x => x.Action == action);
        if (!string.IsNullOrWhiteSpace(actorType))
            q = q.Where(x => x.ActorType == actorType);
        var total = await q.CountAsync();
        var list = await q
            .Skip((page - 1) * limit)
            .Take(limit)
            .Select(x => new AuditLogDto(x.Id, x.Timestamp, x.ActorType, x.ActorId, x.Action, x.EntityType, x.EntityId, x.Details, x.IpAddress))
            .ToListAsync();
        return new AuditLogListResponse(true, list, new PaginationInfo(page, limit, total));
    }

    private string? GetClientIp()
    {
        var context = _httpContextAccessor.HttpContext;
        if (context == null) return null;
        var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwarded))
            return forwarded.Split(',')[0].Trim();
        return context.Connection.RemoteIpAddress?.ToString();
    }
}
