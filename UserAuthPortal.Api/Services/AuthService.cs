using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UserAuthPortal.Api.Data;
using UserAuthPortal.Api.Models;
using UserAuthPortal.Shared;

namespace UserAuthPortal.Api.Services;

public sealed class AuthService(
    AuthDbContext dbContext,
    IPasswordHasher<User> passwordHasher,
    LoginAttemptTracker attemptTracker)
{
    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var username = request.Username.Trim();
        var password = request.Password;

        if (username.Length < 3 || string.IsNullOrWhiteSpace(password) || password.Length < 4)
        {
            return new RegisterResponse(false, "Failed to register: invalid username or password.");
        }

        var normalizedUsername = NormalizeUsername(username);
        var exists = await dbContext.Users
            .AnyAsync(u => u.NormalizedUsername == normalizedUsername, cancellationToken);

        if (exists)
        {
            return new RegisterResponse(false, "Failed to register: username is already registered.");
        }

        var user = new User
        {
            Username = username,
            NormalizedUsername = normalizedUsername,
            CreatedAtUtc = DateTime.UtcNow
        };
        user.PasswordHash = passwordHasher.HashPassword(user, password);

        dbContext.Users.Add(user);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return new RegisterResponse(false, "Failed to register: username is already registered.");
        }

        return new RegisterResponse(true, "Success to register. You can now log in.");
    }

    public async Task<LoginResponse> LoginAsync(
        LoginRequest request,
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        var currentFailures = attemptTracker.GetFailedCount(sessionId);
        if (currentFailures > LoginAttemptTracker.MaxAllowedFailuresBeforeLock)
        {
            return new LoginResponse(
                false,
                "Account access is locked due to too many failed login attempts.",
                null,
                currentFailures,
                true);
        }

        var username = request.Username.Trim();
        var password = request.Password;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            return new LoginResponse(
                false,
                "Username and password are required.",
                null,
                currentFailures,
                false);
        }

        var normalizedUsername = NormalizeUsername(username);
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.NormalizedUsername == normalizedUsername, cancellationToken);

        if (user is not null)
        {
            var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
            if (verification != PasswordVerificationResult.Failed)
            {
                attemptTracker.Reset(sessionId);
                return new LoginResponse(
                    true,
                    "Success to login.",
                    user.Username,
                    0,
                    false);
            }
        }

        var failedAttempts = attemptTracker.RecordFailure(sessionId);
        var isLocked = failedAttempts > LoginAttemptTracker.MaxAllowedFailuresBeforeLock;

        return new LoginResponse(
            false,
            isLocked
                ? "Failed to login. Too many failed attempts — screen locked."
                : "Failed to login: invalid username or password.",
            null,
            failedAttempts,
            isLocked);
    }

    public AuthLockStatusResponse GetLockStatus(string sessionId)
    {
        var failedAttempts = attemptTracker.GetFailedCount(sessionId);
        return new AuthLockStatusResponse(
            failedAttempts,
            failedAttempts > LoginAttemptTracker.MaxAllowedFailuresBeforeLock);
    }

    public void ResetLock(string sessionId) => attemptTracker.Reset(sessionId);

    private static string NormalizeUsername(string username) => username.ToUpperInvariant();
}
