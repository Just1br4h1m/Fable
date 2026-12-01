using Fable.Application.Abstractions.Services;
using Fable.Application.Models;
using Microsoft.AspNetCore.Mvc;

namespace Fable.WebAPI.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController: ControllerBase
{
    private readonly ILogger<AuthController> _logger;
    private readonly IUserService  _userService;

    public AuthController(
        ILogger<AuthController> logger, 
        IUserService userService)
    {
        _logger = logger;
        _userService = userService;
    }
    
    [HttpPost("register")]
    public async Task<ActionResult<Guid>> Register(
        [FromBody] RegisterDto request,
        CancellationToken ct)
    {
        Guid userId = await _userService.RegisterAsync(request, ct);
        return userId;
    }

    [HttpPost("login")]
    public async Task<ActionResult<TokenDto>> Login(
        [FromBody] LoginDto request,
        CancellationToken ct)
    {
        TokenDto token = await _userService.LoginAsync(request, ct);
        return Ok(token);
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<TokenDto>> RefreshToken(
        CancellationToken ct
    )
    {
        HttpContext context = new DefaultHttpContext();
        if (!Request.Cookies.TryGetValue("refresh_token", out string? refreshToken) || string.IsNullOrEmpty(refreshToken))
        {
            return Unauthorized("Refresh token is missing.");
        }
        
        TokenDto token = await _userService.RefreshTokenAsync(refreshToken, ct);
        
        
#warning revisit this
        var options = new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddDays(7),
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = false,
            Path = "/",
        };

        context.Response.Cookies.Append("session_token", token.AccessToken ?? "", options);
        context.Response.Cookies.Append("refresh_token", token.RefreshToken ?? "", options);

        return Ok(token);
    }
}