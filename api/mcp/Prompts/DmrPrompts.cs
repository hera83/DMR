using System.ComponentModel;
using ModelContextProtocol.Server;

namespace api.Mcp.Prompts;

[McpServerPromptType]
public class DmrPrompts
{
    [McpServerPrompt(Name = "dmr_lookup_vehicle", Title = "Slå et køretøj op i DMR")]
    [Description("""
        Trin for trin: tjek, hvor friske DMR-dataene er, slå et køretøj op på nummerpladen, og opsummér de vigtigste oplysninger.
        Adgang: Alle nøgler (master-nøglen og udstedte nøgler).
        """)]
    public static string LookupVehicle(
        [Description("Registreringsnummeret (nummerpladen), fx AB12345. Mellemrum fjernes.")] string registreringNummer) => $"""
        Slå køretøjet med registreringsnummer {registreringNummer} op i DMR, og giv brugeren et overblik. Følg trinene:

        1. Kald `health_get`, og notér `dmrDataFreshness` (status og `sourceFileModifiedAt`). Er status `Unhealthy` eller `Warning`, så fortæl brugeren, at dataene kan være forældede.
        2. Kald `dmr_get_vehicle` med `registreringNummer` = "{registreringNummer.Replace(" ", string.Empty)}". Får du `404 Not Found`, så tjek stavningen med brugeren og stop.
        3. Opsummér mærke, model og variant, art, status, første registrering, drivmidler (`drivmidler`), vægte og seneste syn (`synSynsDato` og `synSynsResultat`). Læs `get_guide` med topic `dmr`, hvis du er i tvivl om et felt.
        4. Nævn, hvilken eksport svaret kommer fra (`datasetSourceFileModifiedAt`).
        """;
}
