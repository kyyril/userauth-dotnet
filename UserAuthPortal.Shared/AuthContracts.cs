using System.ComponentModel.DataAnnotations;

namespace UserAuthPortal.Shared;

public sealed class RegisterRequest
{
    [Required(ErrorMessage = "Username is required.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 50 characters.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(100, MinimumLength = 4, ErrorMessage = "Password must be at least 4 characters.")]
    public string Password { get; set; } = string.Empty;
}

public sealed record RegisterResponse(bool Success, string Message);

public sealed class LoginRequest
{
    [Required(ErrorMessage = "Username is required.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = string.Empty;
}

public sealed record LoginResponse(
    bool Success,
    string Message,
    string? Username,
    int FailedAttempts,
    bool IsLocked);

public sealed record AuthLockStatusResponse(int FailedAttempts, bool IsLocked);
