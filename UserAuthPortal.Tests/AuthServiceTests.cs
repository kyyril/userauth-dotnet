using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UserAuthPortal.Api.Data;
using UserAuthPortal.Api.Models;
using UserAuthPortal.Api.Services;
using UserAuthPortal.Shared;

namespace UserAuthPortal.Tests;

public sealed class AuthServiceTests
{
    private static AuthService CreateSut(out AuthDbContext dbContext)
    {
        var options = new DbContextOptionsBuilder<AuthDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        dbContext = new AuthDbContext(options);
        return new AuthService(
            dbContext,
            new PasswordHasher<User>(),
            new LoginAttemptTracker());
    }

    [Fact]
    public async Task RegisterAsync_WhenUsernameIsNew_InsertsHashedUserAndReturnsSuccess()
    {
        var sut = CreateSut(out var dbContext);

        var response = await sut.RegisterAsync(new RegisterRequest
        {
            Username = "  alice  ",
            Password = "secret123"
        });

        Assert.True(response.Success);

        var savedUser = await dbContext.Users.SingleAsync();
        Assert.Equal("alice", savedUser.Username);
        Assert.Equal("ALICE", savedUser.NormalizedUsername);
        Assert.NotEqual("secret123", savedUser.PasswordHash);
    }

    [Fact]
    public async Task RegisterAsync_WhenUsernameAlreadyRegistered_ReturnsFailure()
    {
        var sut = CreateSut(out var dbContext);
        await sut.RegisterAsync(new RegisterRequest { Username = "Alice", Password = "secret123" });

        var duplicate = await sut.RegisterAsync(new RegisterRequest { Username = "alice", Password = "other456" });

        Assert.False(duplicate.Success);
        Assert.Contains("failed", duplicate.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, await dbContext.Users.CountAsync());
    }

    [Fact]
    public async Task LoginAsync_WhenCredentialsMatch_ReturnsSuccessAndResetsCounter()
    {
        var sut = CreateSut(out _);
        const string sessionId = "session-1";

        await sut.RegisterAsync(new RegisterRequest { Username = "bob", Password = "pass123" });

        await sut.LoginAsync(new LoginRequest { Username = "bob", Password = "wrong" }, sessionId);
        await sut.LoginAsync(new LoginRequest { Username = "bob", Password = "wrong" }, sessionId);

        var success = await sut.LoginAsync(new LoginRequest { Username = "bob", Password = "pass123" }, sessionId);

        Assert.True(success.Success);
        Assert.Equal("bob", success.Username);
        Assert.Equal(0, success.FailedAttempts);
        Assert.False(success.IsLocked);
    }

    [Fact]
    public async Task LoginAsync_WhenFailuresExceedThree_LocksOnFourthFailure()
    {
        var sut = CreateSut(out _);
        const string sessionId = "session-lock";

        await sut.RegisterAsync(new RegisterRequest { Username = "carol", Password = "correct" });

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            var result = await sut.LoginAsync(
                new LoginRequest { Username = "carol", Password = "wrong" },
                sessionId);

            Assert.False(result.Success);
            Assert.Equal(attempt, result.FailedAttempts);
            Assert.False(result.IsLocked);
        }

        var fourthAttempt = await sut.LoginAsync(
            new LoginRequest { Username = "carol", Password = "wrong" },
            sessionId);

        Assert.False(fourthAttempt.Success);
        Assert.Equal(4, fourthAttempt.FailedAttempts);
        Assert.True(fourthAttempt.IsLocked);

        var blockedValidAttempt = await sut.LoginAsync(
            new LoginRequest { Username = "carol", Password = "correct" },
            sessionId);

        Assert.False(blockedValidAttempt.Success);
        Assert.True(blockedValidAttempt.IsLocked);
    }

    [Fact]
    public async Task ResetLock_ClearsCounterAndAllowsLoginAgain()
    {
        var sut = CreateSut(out _);
        const string sessionId = "session-reset";

        await sut.RegisterAsync(new RegisterRequest { Username = "dave", Password = "correct" });

        for (var i = 0; i < 4; i++)
        {
            await sut.LoginAsync(new LoginRequest { Username = "dave", Password = "bad" }, sessionId);
        }

        Assert.True(sut.GetLockStatus(sessionId).IsLocked);

        sut.ResetLock(sessionId);

        var statusAfterReset = sut.GetLockStatus(sessionId);
        Assert.False(statusAfterReset.IsLocked);
        Assert.Equal(0, statusAfterReset.FailedAttempts);

        var loginResult = await sut.LoginAsync(new LoginRequest { Username = "dave", Password = "correct" }, sessionId);
        Assert.True(loginResult.Success);
    }
}
