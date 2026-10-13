using api.Dtos.Logs;
using api.Infrastructure.Authentication;
using api.Repositories.Logs.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>Searches the app's logs (every log line in the API). Master key only.</summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
public class LogsController(ILogRepository logRepository) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<SearchLogsResponseDto>> Search([FromQuery] SearchLogsRequestDto request, CancellationToken cancellationToken)
    {
        var page = await logRepository.SearchAsync(request.ToSearchLogsDto(), cancellationToken);
        return Ok(page.ToSearchLogsResponseDto());
    }
}
