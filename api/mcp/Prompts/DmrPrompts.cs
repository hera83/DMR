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

    [McpServerPrompt(Name = "dmr_find_vehicles", Title = "Find køretøjer i DMR")]
    [Description("""
        Trin for trin: oversæt en beskrivelse (nummerplade, stelnummer eller mærke, model, art, status og modelår) til en søgning, find og tæl køretøjerne, og hent detaljer på dem, brugeren vil se nærmere på.
        Adgang: Alle nøgler (master-nøglen og udstedte nøgler).
        """)]
    public static string FindVehicles(
        [Description("Hvad der skal findes med brugerens egne ord, fx \"registrerede Tesla Model 3\", \"alle biler, der har haft AB12345\" eller stelnummeret.")] string soegning) => $"""
        Find køretøjerne, som brugeren beskriver sådan: "{soegning}". Følg trinene:

        1. Vælg filtrene til `dmr_get_all`. Mindst ét af `registreringNummer` (en nummerplade, uden mellemrum), `stelNummer` (et VIN) og `maerkeNavn` (et mærke, matcher på starten af navnet) skal være sat. Indsnævr med `modelNavn` (indeholder), `status` (fx Registreret), `koeretoejArtNavn` (fx Personbil) og `modelAarFra`/`modelAarTil`. Mangler både nummerplade, stelnummer og mærke, så spørg brugeren.
        2. Kald `dmr_get_all` med filtrene og `pageSize` 25. Er `totalCount` 0, så prøv et kortere `maerkeNavn` eller `modelNavn` (samme model kan stå på flere måder, fx både "3" og "Model 3"), og fortæl brugeren, hvad du prøvede.
        3. Er `totalCount` stort, så fortæl antallet, og foreslå at indsnævre (fx `status` Registreret) frem for at hente alle sider. Hent kun flere sider med `page`, hvis brugeren beder om det.
        4. Vis køretøjerne som en kort liste med nummerplade, mærke, model, variant, modelår, status og `koeretoejIdent`. Søges der på en nummerplade, så står det aktive køretøj først, og resten er historikken.
        5. Vil brugeren se et køretøj nærmere, så kald `dmr_get_by_id` med dets `koeretoejIdent`. Læs `get_guide` med topic `dmr`, hvis du er i tvivl om et felt.
        6. Nævn, hvilken eksport svaret kommer fra (`datasetSourceFileModifiedAt`).
        """;
}
