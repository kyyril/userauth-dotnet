using Microsoft.AspNetCore.Mvc;
using UserAuthPortal.Api.Services;
using UserAuthPortal.Shared;

namespace UserAuthPortal.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(AuthService authService) : ControllerBase
{
    private const string SessionHeaderName = "X-Session-Id";

    [HttpPost("register")]
    public async Task<ActionResult<RegisterResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var response = await authService.RegisterAsync(request, cancellationToken);
        return response.Success ? Ok(response) : Conflict(response);
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var response = await authService.LoginAsync(request, GetSessionId(), cancellationToken);
        if (response.Success)
        {
            return Ok(response);
        }

        return response.IsLocked
            ? StatusCode(StatusCodes.Status423Locked, response)
            : Unauthorized(response);
    }

    [HttpGet("status")]
    public ActionResult<AuthLockStatusResponse> GetStatus() =>
        Ok(authService.GetLockStatus(GetSessionId()));

    [HttpPost("reset-lock")]
    public IActionResult ResetLock()
    {
        authService.ResetLock(GetSessionId());
        return NoContent();
    }

    private string GetSessionId()
    {
        var raw = Request.Headers[SessionHeaderName].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "default";
        }

        return raw.Length <= 64 ? raw : raw[..64];
    }
}
