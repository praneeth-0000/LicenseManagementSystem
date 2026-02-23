using LicenseManagementSystem.Api.DTOs;

namespace LicenseManagementSystem.Api.Services;

public interface IAuditService
{
    Task LogAsync(string actorType, int? actorId, string action, string? entityType = null, int? entityId = null, string? details = null);
    Task<AuditLogListResponse> ListAsync(int page, int limit, string? action = null, string? actorType = null);
}
