using Fable.Application.Abstractions.Services;
using Fable.Application.Models.University;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fable.WebAPI.Controllers;

[Authorize(Roles = "SysAdmin")]
[Authorize]
[ApiController]
[Route("api/admin")]
public class ApplicationController(
    IApplicationManagementService applicationManagementService,
    ILogger<ApplicationController> logger)
    : ControllerBase
{
    
    [HttpPost("universities")]
    public async Task<ActionResult<UniversityDetailsDto>> AddUniversity(
        [FromBody] UniversityDto university,
        CancellationToken cancellationToken)
    {
        return await applicationManagementService.AddNewUniversityAsync(university, cancellationToken);
    }

    [HttpGet("universities/{universityId:guid}")]
    public async Task<ActionResult<UniversityDetailsDto>> GetUniversity(
        Guid universityId,
        CancellationToken cancellationToken)
    {
        return await applicationManagementService.GetUniversityAsync(universityId, cancellationToken);
    }

    [HttpGet("universities")]
    public async Task<ActionResult<IEnumerable<UniversityDetailsDto>>> GetUniversities(
        CancellationToken cancellationToken)
    {
        IEnumerable<UniversityDetailsDto> results = await applicationManagementService.GetUniversitiesAsync(cancellationToken);
        return Ok(results);
    }
}