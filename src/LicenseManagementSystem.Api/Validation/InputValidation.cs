using System.Text.RegularExpressions;

namespace LicenseManagementSystem.Api.Validation;

public static class InputValidation
{
    public const int NameMaxLength = 255;
    public const int PhoneMaxLength = 20;
    public const int PasswordMinLength = 6;

    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>Phone: digits, optional + at start, spaces, hyphens, parentheses; max 20 chars (README: VARCHAR(20)).</summary>
    private static readonly Regex PhoneRegex = new(
        @"^\+?[0-9\s\-\(\)]{10,20}$",
        RegexOptions.Compiled);

    public static string? ValidateEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "Email is required.";
        value = value.Trim();
        if (value.Length > 255) return "Email is too long.";
        if (!EmailRegex.IsMatch(value)) return "Email format is invalid.";
        return null;
    }

    public static string? ValidatePhone(string? value)
    {
        if (value == null) return null;
        value = value.Trim();
        if (value.Length == 0) return null;
        if (value.Length > PhoneMaxLength) return $"Phone must be at most {PhoneMaxLength} characters.";
        if (!PhoneRegex.IsMatch(value)) return "Phone must contain only digits, spaces, +, -, or parentheses (e.g. +91 9898989898).";
        var digitCount = value.Count(char.IsDigit);
        if (digitCount < 10) return "Phone must have at least 10 digits.";
        return null;
    }

    public static string? ValidateName(string? value, bool required = true)
    {
        if (string.IsNullOrWhiteSpace(value))
            return required ? "Name is required." : null;
        value = value.Trim();
        if (value.Length > NameMaxLength) return $"Name must be at most {NameMaxLength} characters.";
        return null;
    }

    public static string? ValidatePassword(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "Password is required.";
        if (value.Length < PasswordMinLength)
            return $"Password must be at least {PasswordMinLength} characters.";
        return null;
    }
}
