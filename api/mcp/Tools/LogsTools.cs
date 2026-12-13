using System.ComponentModel;
using api.Dtos.Logs;
using api.Infrastructure.Authentication;
using api.Infrastructure.Mcp;
using api.Repositories.Logs.Interfaces;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;

namespace api.Mcp.Tools;

[McpServerToolType]
public class LogsTools(ILogRepository logRepository)
{
    [Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
    [McpServerTool(Name = "logs_search", Title = "Søg i loggen",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Søger i serverens log med filter på level, tekst og tidsinterval (UTC) og returnerer én side med de nyeste først.
        Brug den til fejlfinding, fx til at finde fejlede DMR-indlæsninger eller fejl omkring et bestemt tidspunkt. Hent flere med page.
        Adgang: Kun master-nøglen.
        Fejl: 400 ved ugyldigt input.
        API: GET /api/Logs/Search
        """)]
    public async Task<SearchLogsResponseDto> Search(
        [Description("Filtre og paging. Alle filtre er valgfrie.")] SearchLogsRequestDto request,
        CancellationToken cancellationToken)
    {
        McpValidation.Validate(request);
        var result = await logRepository.SearchAsync(request.ToSearchLogsDto(), cancellationToken);
        return result.ToSearchLogsResponseDto();
    }
}
