using System.ComponentModel;
using api.Infrastructure.Mcp;
using ModelContextProtocol.Server;

namespace api.Mcp.Tools;

[McpServerToolType]
public class GuideTools
{
    [McpServerTool(Name = "get_guide", Title = "Læs guiden",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("""
        Returnerer brugsguiden til denne server som markdown: begreber, felter, regler og arbejdsgange trin for trin.
        Kald den uden topic for at få oversigten og listen over emner. Læs emnet for et område, før du bruger dets tools første gang.
        Adgang: Alle nøgler (master-nøglen og udstedte nøgler).
        Fejl: 404, hvis emnet ikke findes.
        """)]
    public static string GetGuide(
        [Description("Emnet, fx et tool-præfiks som dmr, keys eller logs. Udelad for at få oversigten med alle emner.")] string? topic = null)
    {
        if (string.IsNullOrWhiteSpace(topic))
        {
            return McpGuide.Read(McpGuide.OverviewTopic) + "\n\n## Emner\n\n" +
                string.Join("\n", McpGuide.Topics.Select(x => $"- `{x}`: {McpGuide.Title(x)}"));
        }

        return McpGuide.Read(topic)
            ?? throw McpErrors.NotFound($"Emnet '{topic}' findes ikke. Emner: {string.Join(", ", McpGuide.Topics)}.");
    }
}
