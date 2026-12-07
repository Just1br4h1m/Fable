using System.Security.Claims;
using Fable.Application.Abstractions.Services;
using Fable.Application.Models.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fable.WebAPI.Controllers;

[ApiController]
[Route("api/users")]
public class UserController(
    ILogger<UserController> logger,
    IUserService userService)
    : ControllerBase
{
    private readonly ILogger<UserController> _logger = logger;

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> GetUser(
        CancellationToken ct)
    {
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdString))
            return Unauthorized();
        
        Guid userId = Guid.Parse(userIdString);
        
        UserDto user = await userService.GetAsync(userId, ct);
        return Ok(user);
    }

    [Authorize]
    [HttpPut("edit")]
    public async Task<IActionResult> UpdateUser(
        [FromBody] UserUpdateDto user,
        CancellationToken ct)
    {
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdString))
            return Unauthorized();
        
        Guid userId = Guid.Parse(userIdString);
        
        await userService.UpdateAsync(userId, user, ct);
        return NoContent();
    }
    
    [Authorize(Roles = "Admin")]
    [HttpDelete("{userId}/remove")]
    public async Task<ActionResult<bool>> DeleteUser(
        Guid userId,
        CancellationToken ct)
    {
        bool isDeleted = await userService.DeleteAsync(userId, ct);
        return Ok(isDeleted);
    }
}