using System.Net.Http.Json;
using UserAuthPortal.Shared;

namespace UserAuthPortal.Client.Services;

public sealed class AuthApiClient(HttpClient httpClient, AuthSessionState sessionState)
{
    private const string SessionHeaderName = "X-Session-Id";

    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request)
    {
        try
        {
            using var message = await CreateRequestAsync(HttpMethod.Post, "api/auth/register", request);
            using var response = await httpClient.SendAsync(message);
            var payload = await response.Content.ReadFromJsonAsync<RegisterResponse>();

            return payload ?? new RegisterResponse(
                false,
                "Unexpected response from server while registering.");
        }
        catch (HttpRequestException)
        {
            return new RegisterResponse(
                false,
                "Cannot reach the authentication API. Ensure the backend server is running.");
        }
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        try
        {
            using var message = await CreateRequestAsync(HttpMethod.Post, "api/auth/login", request);
            using var response = await httpClient.SendAsync(message);
            var payload = await response.Content.ReadFromJsonAsync<LoginResponse>();

            if (payload is null)
            {
                return new LoginResponse(
                    false,
                    "Unexpected response from server while signing in.",
                    null,
                    sessionState.FailedAttempts,
                    sessionState.IsLocked);
            }

            if (payload.Success && !string.IsNullOrEmpty(payload.Username))
            {
                sessionState.SetAuthenticatedUser(payload.Username);
            }
            else
            {
                sessionState.UpdateAttemptStatus(payload.FailedAttempts, payload.IsLocked);
            }

            return payload;
        }
        catch (HttpRequestException)
        {
            return new LoginResponse(
                false,
                "Cannot reach the authentication API. Ensure the backend server is running.",
                null,
                sessionState.FailedAttempts,
                sessionState.IsLocked);
        }
    }

    public async Task<AuthLockStatusResponse> GetStatusAsync()
    {
        try
        {
            using var message = await CreateRequestAsync<object?>(HttpMethod.Get, "api/auth/status", null);
            using var response = await httpClient.SendAsync(message);
            if (!response.IsSuccessStatusCode)
            {
                return new AuthLockStatusResponse(sessionState.FailedAttempts, sessionState.IsLocked);
            }

            var payload = await response.Content.ReadFromJsonAsync<AuthLockStatusResponse>();
            if (payload is null)
            {
                return new AuthLockStatusResponse(sessionState.FailedAttempts, sessionState.IsLocked);
            }

            sessionState.UpdateAttemptStatus(payload.FailedAttempts, payload.IsLocked);
            return payload;
        }
        catch (HttpRequestException)
        {
            return new AuthLockStatusResponse(sessionState.FailedAttempts, sessionState.IsLocked);
        }
    }

    public async Task<bool> ResetLockAsync()
    {
        try
        {
            using var message = await CreateRequestAsync<object?>(HttpMethod.Post, "api/auth/reset-lock", null);
            using var response = await httpClient.SendAsync(message);
            sessionState.UpdateAttemptStatus(0, false);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            sessionState.UpdateAttemptStatus(0, false);
            return false;
        }
    }

    private async Task<HttpRequestMessage> CreateRequestAsync<T>(HttpMethod method, string uri, T? body)
    {
        var sessionId = await sessionState.GetSessionIdAsync();
        var request = new HttpRequestMessage(method, uri);
        request.Headers.TryAddWithoutValidation(SessionHeaderName, sessionId);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }
}
