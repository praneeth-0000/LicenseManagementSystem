namespace LicenseManagementSystem.Api.DTOs;

public record AdminLoginRequest(string Email, string Password);
public record AdminLoginResponse(bool Success, string? Token, string? Email, int? ExpiresIn);
public record CustomerLoginRequest(string Email, string Password);
public record CustomerLoginResponse(bool Success, string? Token, string? Name, string? Phone, int? ExpiresIn);
public record CustomerSignupRequest(string Name, string Email, string Password, string Phone);
public record CustomerSignupResponse(bool Success, string? Message, string? Token, string? Name, string? Phone, int? ExpiresIn);
public record SDKAuthResponse(bool Success, string? ApiKey, string? Token, string? Name, string? Phone, int? ExpiresIn);
