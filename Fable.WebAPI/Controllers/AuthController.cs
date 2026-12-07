using System.Security.Claims;
using Fable.Application.Abstractions.Repositories;
using Fable.Application.Abstractions.Services;
using Fable.Application.Models;
using Fable.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fable.WebAPI.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    ILogger<AuthController> logger,
    IAuthenticationService authenticationService,
    IUserService userService)
    : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<Guid>> Register(
        [FromBody] RegisterDto request,
        CancellationToken cancellationToken)
    {
        Guid userId = await userService.RegisterAsync(request, cancellationToken);
        return userId;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginDto request,
        CancellationToken cancellationToken)
    {
        TokenDto token = await userService.LoginAsync(request, cancellationToken);
        
        Response.Cookies.Append("session_token", token.AccessToken);
        Response.Cookies.Append("refresh_token", token.RefreshToken);

        return Ok();
    }
    
    [HttpPost("refresh")]
    public async Task<IActionResult> RefreshToken(
        CancellationToken cancellationToken
    )
    {
        if (!Request.Cookies.TryGetValue("refresh_token", out string? refreshToken) || string.IsNullOrEmpty(refreshToken))
        {
            return Unauthorized("Refresh token is missing.");
        }

        Guid userId = await authenticationService.RetrieveUserId(refreshToken, cancellationToken);
        
        TokenDto token = await userService.RefreshTokenAsync(userId, refreshToken, cancellationToken);
        
        Response.Cookies.Append("session_token", token.AccessToken);
        Response.Cookies.Append("refresh_token", token.RefreshToken);
        
        return Ok();
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue("refresh_token", out string? refreshToken) || string.IsNullOrEmpty(refreshToken))
        {
            return Unauthorized("Refresh token is missing.");
        }
        
        Response.Cookies.Delete("session_token");
        Response.Cookies.Delete("refresh_token");
        
        await userService.LogOutAsync(refreshToken, cancellationToken);
        
        return NoContent();
    }
}