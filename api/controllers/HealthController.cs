using api.Dtos.Health;
using api.Managers.Health.Dtos;
using api.Managers.Health.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Keepalive + DMR data freshness. Anonymous on purpose: uptime monitors and load balancers usually can't
/// send an API key.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[AllowAnonymous]
public class HealthController(IHealthManager healthManager) : ControllerBase
{
    /// <summary>503 when Unhealthy so monitors can alert on it; 200 otherwise (Warning included).</summary>
    [HttpGet]
    public async Task<ActionResult<CheckHealthResponseDto>> Check(CancellationToken cancellationToken)
    {
        var health = await healthManager.CheckAsync(cancellationToken);
        var response = health.ToCheckHealthResponseDto();
        return health.Status == HealthStatus.Unhealthy
            ? StatusCode(StatusCodes.Status503ServiceUnavailable, response)
            : Ok(response);
    }
}
