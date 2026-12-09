using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using UserAuthPortal.Api.Data;
using UserAuthPortal.Shared;

namespace UserAuthPortal.Tests;

public sealed class AuthEndpointTests : IClassFixture<AuthEndpointTests.TestApiFactory>
{
    private readonly TestApiFactory _factory;

    public AuthEndpointTests(TestApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Register_ThenLogin_SucceedsOverHttp()
    {
        using var client = _factory.CreateClient();
        var sessionId = Guid.NewGuid().ToString("N");
        client.DefaultRequestHeaders.Add("X-Session-Id", sessionId);

        var username = $"user_{Guid.NewGuid():N}"[..16];

        var registerResponse = await client.PostAsJsonAsync("api/auth/register", new RegisterRequest
        {
            Username = username,
            Password = "password123"
        });

        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);
        var registerBody = await registerResponse.Content.ReadFromJsonAsync<RegisterResponse>();
        Assert.NotNull(registerBody);
        Assert.True(registerBody.Success);

        var duplicateResponse = await client.PostAsJsonAsync("api/auth/register", new RegisterRequest
        {
            Username = username.ToUpperInvariant(),
            Password = "password123"
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);

        var loginResponse = await client.PostAsJsonAsync("api/auth/login", new LoginRequest
        {
            Username = username,
            Password = "password123"
        });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var loginBody = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(loginBody);
        Assert.True(loginBody.Success);
        Assert.Equal(username, loginBody.Username);
    }

    [Fact]
    public async Task Login_FourFailedAttempts_ReturnsUnauthorizedThreeTimesThenLocked()
    {
        using var client = _factory.CreateClient();
        var sessionId = Guid.NewGuid().ToString("N");
        client.DefaultRequestHeaders.Add("X-Session-Id", sessionId);

        var username = $"lock_{Guid.NewGuid():N}"[..16];
        await client.PostAsJsonAsync("api/auth/register", new RegisterRequest
        {
            Username = username,
            Password = "valid-password"
        });

        for (var i = 1; i <= 3; i++)
        {
            var res = await client.PostAsJsonAsync("api/auth/login", new LoginRequest
            {
                Username = username,
                Password = "wrong-password"
            });

            Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
            var body = await res.Content.ReadFromJsonAsync<LoginResponse>();
            Assert.NotNull(body);
            Assert.Equal(i, body.FailedAttempts);
            Assert.False(body.IsLocked);
        }

        var lockedRes = await client.PostAsJsonAsync("api/auth/login", new LoginRequest
        {
            Username = username,
            Password = "wrong-password"
        });

        Assert.Equal(HttpStatusCode.Locked, lockedRes.StatusCode);
        var lockedBody = await lockedRes.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(lockedBody);
        Assert.Equal(4, lockedBody.FailedAttempts);
        Assert.True(lockedBody.IsLocked);

        var resetRes = await client.PostAsync("api/auth/reset-lock", null);
        Assert.Equal(HttpStatusCode.NoContent, resetRes.StatusCode);

        var validRes = await client.PostAsJsonAsync("api/auth/login", new LoginRequest
        {
            Username = username,
            Password = "valid-password"
        });
        Assert.Equal(HttpStatusCode.OK, validRes.StatusCode);
    }

    public sealed class TestApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = $"AuthTestDb_{Guid.NewGuid():N}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<AuthDbContext>>();
                services.RemoveAll<DbContextOptions<AuthDbContext>>();
                services.RemoveAll<AuthDbContext>();
                services.AddDbContext<AuthDbContext>(options =>
                    options.UseInMemoryDatabase(_databaseName));
            });
        }
    }
}
