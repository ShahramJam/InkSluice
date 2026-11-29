using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace InkSluice.Shared.Auth;

public class RegisterRequest
{
    [Required(ErrorMessage = "Display name is required.")]
    [MinLength(2, ErrorMessage = "Display name must be at least 2 characters.")]
    [MaxLength(60)]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
    public string Password { get; set; } = string.Empty;
}

public class LoginRequest
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = string.Empty;
}

public record AuthResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    int UserId,
    string DisplayName,
    string Email,
    List<string> Roles);
