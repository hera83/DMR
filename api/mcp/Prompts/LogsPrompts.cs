using System.ComponentModel;
using api.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;

namespace api.Mcp.Prompts;

[McpServerPromptType]
public class LogsPrompts
{
    [Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
    [McpServerPrompt(Name = "logs_find_errors", Title = "Find fejl i loggen")]
    [Description("""
        Trin for trin: find fejl og advarsler omkring et tidspunkt eller i en periode, og forklar dem.
        Adgang: Kun master-nøglen.
        """)]
    public static string FindErrors(
        [Description("Tidspunkt eller periode i fri tekst, fx \"i nat\" eller \"2026-12-13 kl. 06\". Udelad for de seneste 24 timer.")] string? when = null) => $"""
        Find fejl i serverens log {(string.IsNullOrWhiteSpace(when) ? "fra de seneste 24 timer" : $"omkring {when}")}. Følg trinene:

        1. Omregn perioden til UTC (ISO 8601). Kald `health_get`, hvis du skal kende serverens tid.
        2. Kald `logs_search` med `level` = "Error", `fromUtc` og `toUtc` for perioden og `pageSize` = 50.
        3. Kald `logs_search` igen med `level` = "Warning" for samme periode.
        4. Gruppér linjerne efter besked, og forklar de vigtigste fejl. Fejl fra FTP-serveren nævner de konfigurationsnøgler, der skal tjekkes (fx `Ftp:Host`).
        5. Er `totalCount` større end antallet af linjer, så hent flere sider med `page`, eller fortæl brugeren, at der er flere.
        """;
}
