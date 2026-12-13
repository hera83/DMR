using System.ComponentModel;
using api.Dtos.Health;
using api.Managers.Health.Interfaces;
using ModelContextProtocol.Server;

namespace api.Mcp.Tools;

[McpServerToolType]
public class HealthTools(IHealthManager healthManager)
{
    // Ingen [AllowAnonymous]: /mcp kræver altid en nøgle (mcp.md regel 25).
    [McpServerTool(Name = "health_get", Title = "Tjek serverens status",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Returnerer serverens status, tiden i UTC og hvor friske DMR-dataene er (dmrDataFreshness).
        Brug den til at tjekke, at serveren svarer, og før et køretøjsopslag, hvis det betyder noget, hvor nye dataene er. Status Unhealthy er et svar og ikke en fejl: API'et svarer 503 med samme indhold.
        Adgang: Alle nøgler (master-nøglen og udstedte nøgler).
        Fejl: ingen forventede.
        API: GET /api/Health/Get
        """)]
    public async Task<GetHealthResponseDto> Get(CancellationToken cancellationToken)
    {
        var health = await healthManager.CheckAsync(cancellationToken);
        return health.ToGetHealthResponseDto();
    }
}
