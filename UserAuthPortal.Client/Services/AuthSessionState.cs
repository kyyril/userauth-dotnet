using Microsoft.JSInterop;

namespace UserAuthPortal.Client.Services;

public enum NotificationKind
{
    Success,
    Error,
    Warning
}

public sealed record FlashNotification(string Message, NotificationKind Kind);

public sealed class AuthSessionState(IJSRuntime jsRuntime)
{
    private const string SessionStorageKey = "userauthportal.sessionId";
    private string? _cachedSessionId;
    private FlashNotification? _pendingNotification;

    public string? AuthenticatedUsername { get; private set; }
    public int FailedAttempts { get; private set; }
    public bool IsLocked { get; private set; }

    public async Task<string> GetSessionIdAsync()
    {
        if (!string.IsNullOrEmpty(_cachedSessionId))
        {
            return _cachedSessionId;
        }

        try
        {
            var existing = await jsRuntime.InvokeAsync<string?>("sessionStorage.getItem", SessionStorageKey);
            if (!string.IsNullOrWhiteSpace(existing))
            {
                _cachedSessionId = existing;
                return existing;
            }

            var created = Guid.NewGuid().ToString("N");
            await jsRuntime.InvokeVoidAsync("sessionStorage.setItem", SessionStorageKey, created);
            _cachedSessionId = created;
            return created;
        }
        catch (JSException)
        {
            _cachedSessionId ??= Guid.NewGuid().ToString("N");
            return _cachedSessionId;
        }
    }

    public void UpdateAttemptStatus(int failedAttempts, bool isLocked)
    {
        FailedAttempts = failedAttempts;
        IsLocked = isLocked;
    }

    public void SetAuthenticatedUser(string username)
    {
        AuthenticatedUsername = username;
        FailedAttempts = 0;
        IsLocked = false;
    }

    public void SignOut()
    {
        AuthenticatedUsername = null;
    }

    public void SetFlash(string message, NotificationKind kind)
    {
        _pendingNotification = new FlashNotification(message, kind);
    }

    public FlashNotification? ConsumeFlash()
    {
        var notification = _pendingNotification;
        _pendingNotification = null;
        return notification;
    }
}
