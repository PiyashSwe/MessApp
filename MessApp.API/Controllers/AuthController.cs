using MessApp.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessApp.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    public AuthController(IAuthService auth) => _auth = auth;

    // Anyone can try to log in
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await _auth.LoginAsync(request);
        return result is null
            ? Unauthorized(new { message = "Wrong phone or password." })
            : Ok(result);
    }

    // Only a logged-in Manager can add new members/accounts
    [HttpPost("register")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var (success, error) = await _auth.RegisterAsync(request);
        return success
            ? Ok(new { message = "Account created." })
            : BadRequest(new { message = error });
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        if (!int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var userId))
            return Unauthorized();

        var (success, error) = await _auth.ChangePasswordAsync(userId, request);
        return success ? Ok(new { message = "Password changed successfully." }) : BadRequest(new { message = error });
    }

    // Quick check that the token works
    [HttpGet("me")]
    public IActionResult Me() => Ok(new
    {
        name = User.Identity?.Name,
        role = User.IsInRole("Manager") ? "Manager" : "Member"
    });
}
