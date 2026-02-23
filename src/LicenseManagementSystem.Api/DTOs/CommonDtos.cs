namespace LicenseManagementSystem.Api.DTOs;

public record ErrorResponse(bool Success, string Message);
public record SuccessResponse(bool Success, string Message);
public record PaginationInfo(int Page, int Limit, int Total);
public record AuditLogDto(int Id, DateTime Timestamp, string ActorType, int? ActorId, string Action, string? EntityType, int? EntityId, string? Details, string? IpAddress);
public record AuditLogListResponse(bool Success, List<AuditLogDto> Logs, PaginationInfo? Pagination);
