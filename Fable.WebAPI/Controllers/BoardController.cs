using System.Security.Claims;
using Fable.Application.Abstractions.Services;
using Fable.Application.Models.Board;
using Fable.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fable.WebAPI.Controllers;

[Authorize]
[ApiController]
[Route("api/boards")]
public class BoardController(
    ICacheRepository cacheRepository,
    IBoardManagementService boardManagementService,
    ILogger<BoardController> logger
): ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<BoardDetailsDto>> CreateBoard(CancellationToken cancellationToken)
    {
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdString))
            return Unauthorized();
        
        if (!Guid.TryParse(userIdString, out Guid userId))
            return Unauthorized();

        BoardDetailsDto createdBoard =
            await boardManagementService.CreateNewBoardAsync(userId, cancellationToken);
        await cacheRepository.SetAsync(
            GetCacheKey(createdBoard.UserId),
            createdBoard,
            TimeSpan.FromHours(1),
            cancellationToken);

        return createdBoard;
    }

    [HttpPost("sections")]
    public async Task<ActionResult<BoardDetailsDto>> AddSectionAsync(
        [FromBody] SectionDto section,
        CancellationToken cancellationToken)
    {
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdString))
            return Unauthorized();
        
        if (!Guid.TryParse(userIdString, out Guid userId))
            return Unauthorized();
        
        string cacheKey = GetCacheKey(userId);
        await cacheRepository.RemoveAsync<BoardDetailsDto>(cacheKey, cancellationToken);
        
        var updatedBoard = await boardManagementService.AddSectionAsync(userId, section.sectionType, cancellationToken);
        await cacheRepository.SetAsync(cacheKey, updatedBoard, TimeSpan.FromHours(1), cancellationToken);
        
        return updatedBoard;
    }

    [HttpPut("sections/{sectionId:guid}")]
    public async Task<ActionResult<BoardDetailsDto>> ToggleSectionAsync(
        Guid sectionId,
        [FromBody] SectionToggleDto toggle,
        CancellationToken cancellationToken)
    {
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdString))
            return Unauthorized();
        
        if (!Guid.TryParse(userIdString, out Guid userId))
            return Unauthorized();
        
        string cacheKey = GetCacheKey(userId);
        await cacheRepository.RemoveAsync<BoardDetailsDto>(cacheKey, cancellationToken);
        
        var updatedBoard = await boardManagementService.ToggleSectionAsync(
            userId, sectionId, toggle.Toggle, cancellationToken);
        await cacheRepository.SetAsync(cacheKey, updatedBoard, TimeSpan.FromHours(1), cancellationToken);
        
        return updatedBoard;
    }

    [HttpGet("sections/disabled")]
    public async Task<ActionResult<List<SectionDetailsDto>>> GetDisabledSectionsAsync(
        CancellationToken cancellationToken)
    {
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdString))
            return Unauthorized();
        
        if (!Guid.TryParse(userIdString, out Guid userId))
            return Unauthorized();
        
        var result = await boardManagementService.GetDisabledSectionsAsync(userId, cancellationToken);
        return Ok(result);
    }

    [HttpPatch("sections/{sectionId:guid}")]
    public async Task<ActionResult<BoardDetailsDto>> UpdateSectionAsync(
        Guid sectionId,
        [FromBody] SectionUpdateDto section,
        CancellationToken cancellationToken)
    {
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdString))
            return Unauthorized();
        
        if (!Guid.TryParse(userIdString, out Guid userId))
            return Unauthorized();
        
        string cacheKey = GetCacheKey(userId);
        await cacheRepository.RemoveAsync<BoardDetailsDto>(cacheKey, cancellationToken);
        
        var updatedBoard = await boardManagementService.UpdateSectionAsync(userId, sectionId, section, cancellationToken);
        await cacheRepository.SetAsync(cacheKey, updatedBoard, TimeSpan.FromHours(1), cancellationToken);
        
        return updatedBoard;
    }
    
    [HttpGet]
    public async Task<ActionResult<BoardDetailsDto>> GetBoard(CancellationToken cancellationToken)
    {
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdString))
            return Unauthorized();
        
        if (!Guid.TryParse(userIdString, out Guid userId))
            return Unauthorized();

        string cacheKey = GetCacheKey(userId);
        var board = await cacheRepository.GetAsync<BoardDetailsDto>(cacheKey, cancellationToken);
        
        if (board is null)
        {
            board = await boardManagementService.GetBoardAsync(userId, cancellationToken);
            await cacheRepository.SetAsync(cacheKey, board, TimeSpan.FromHours(1), cancellationToken);
        }
        
        return board;
    }

    [HttpPut]
    public async Task<ActionResult<BoardDetailsDto>> UpdateBoardAsync(
        [FromBody] BoardUpdateDto board,
        CancellationToken cancellationToken)
    {
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdString))
            return Unauthorized();
        
        if (!Guid.TryParse(userIdString, out Guid userId))
            return Unauthorized();

        string cacheKey = GetCacheKey(userId);
        await cacheRepository.RemoveAsync<BoardDetailsDto>(cacheKey, cancellationToken);
        
        var updatedBoard = await boardManagementService.UpdateBoardAsync(userId, board, cancellationToken);
        await cacheRepository.SetAsync(cacheKey, updatedBoard, TimeSpan.FromHours(1), cancellationToken);
        
        return updatedBoard;
    }

    private static string GetCacheKey(Guid userId) => $"user:{userId:N}";
}