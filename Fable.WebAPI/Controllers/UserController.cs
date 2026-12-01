using System.Security.Claims;
using Fable.Application.Abstractions.Services;
using Fable.Application.Models.User;
using Microsoft.AspNetCore.Mvc;

namespace Fable.WebAPI.Controllers;

[ApiController]
[Route("api/users")]
public class UserController: ControllerBase
{
    private readonly ILogger<UserController> _logger;
    private readonly IUserService  _userService;
    
    public  UserController(
        ILogger<UserController> logger, 
        IUserService userService)
    {
        _logger = logger;
        _userService = userService;
    }
    
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> GetUser(
        CancellationToken ct)
    {
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdString))
            return Unauthorized();
        
        Guid userId = Guid.Parse(userIdString);
        
        UserDto user = await _userService.GetAsync(userId, ct);
        return Ok(user);
    }

    [HttpPut("edit")]
    public async Task<ActionResult<UserDto>> UpdateUser(
        [FromBody] UserUpdateDto user,
        CancellationToken ct)
    {
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdString))
            return Unauthorized();
        
        Guid userId = Guid.Parse(userIdString);
        
        UserDto updatedUser = await _userService.UpdateAsync(userId, user, ct);
        return Ok(updatedUser);
    }
    
    [HttpDelete("{userId}/remove")]
    public async Task<ActionResult<bool>> DeleteUser(
        Guid userId,
        CancellationToken ct)
    {
        bool isDeleted = await _userService.DeleteAsync(userId, ct);
        return Ok(isDeleted);
    }
}