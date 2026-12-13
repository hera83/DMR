using api.Dtos.Health;
using api.Managers.Health.Dtos;
using api.Managers.Health.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>Health check med DMR-datafriskhed. Anonym, fordi monitorer og load balancere typisk ikke kan sende en nøgle.</summary>
[ApiController]
[Route("api/[controller]/[action]")]
[AllowAnonymous]
public class HealthController(IHealthManager healthManager) : ControllerBase
{
    /// <summary>503 ved Unhealthy, så monitorer kan alarmere. Ellers 200 (også ved Warning).</summary>
    [HttpGet]
    public async Task<ActionResult<GetHealthResponseDto>> Get(CancellationToken cancellationToken)
    {
        var health = await healthManager.CheckAsync(cancellationToken);
        var response = health.ToGetHealthResponseDto();
        return health.Status == HealthStatus.Unhealthy
            ? StatusCode(StatusCodes.Status503ServiceUnavailable, response)
            : Ok(response);
    }
}
