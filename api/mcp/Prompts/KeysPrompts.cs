using System.ComponentModel;
using api.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;

namespace api.Mcp.Prompts;

[McpServerPromptType]
public class KeysPrompts
{
    [Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
    [McpServerPrompt(Name = "keys_issue_key", Title = "Udsted en API-nøgle")]
    [Description("""
        Trin for trin: tjek, om modtageren allerede har en nøgle, udsted en ny, og giv den rå nøgle til brugeren.
        Adgang: Kun master-nøglen.
        """)]
    public static string IssueKey(
        [Description("Hvem eller hvad nøglen er til, fx n8n-integration.")] string name,
        [Description("Hvem der skal kontaktes om nøglen. Valgfri.")] string? contactName = null) => $"""
        Udsted en API-nøgle til "{name}". Følg trinene:

        1. Kald `keys_get_all`, og se efter aktive nøgler med samme eller et lignende navn. Findes der en, så spørg brugeren, om der skal laves en ny, eller om den eksisterende skal rulles over med `keys_rollover`.
        2. Kald `keys_create` med `name` = "{name}"{(string.IsNullOrWhiteSpace(contactName) ? string.Empty : $" og `contactName` = \"{contactName}\"")}. Spørg brugeren, om nøglen skal udløbe (`expiresAt` i UTC).
        3. Giv brugeren den rå nøgle fra feltet `key` med det samme. Den vises kun denne ene gang og kan ikke hentes igen.
        4. Fortæl, at nøglen sendes i headeren `x-api-key`, og at den giver adgang til både API'et og MCP.
        """;
}
