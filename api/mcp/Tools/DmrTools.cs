using System.ComponentModel;
using api.Dtos.Dmr;
using api.Infrastructure.Mcp;
using api.Repositories.DmrDatasets.Interfaces;
using ModelContextProtocol.Server;

namespace api.Mcp.Tools;

[McpServerToolType]
public class DmrTools(IDmrDatasetRepository dmrDatasetRepository)
{
    [McpServerTool(Name = "dmr_get_vehicle", Title = "Slå et køretøj op",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Slår et køretøj op på registreringsnummer i det nyeste DMR-datasæt og returnerer alle felter fra Motorstyrelsens eksport plus oplysninger om datasættet.
        Har nummeret siddet på flere køretøjer, returneres det aktive (status Registreret og nummeret ikke udløbet). Er intet af dem aktivt, returneres det, der havde nummeret senest: tjek status og registreringNummerUdloebDato.
        Brug den, når brugeren spørger om et køretøj med en nummerplade. Alle køretøjer, der har haft nummeret, findes med dmr_get_all og registreringNummer. Læs get_guide med topic dmr for felternes betydning. Dataene kan være op til en uge gamle (se datasetSourceFileModifiedAt).
        Adgang: Alle nøgler (master-nøglen og udstedte nøgler).
        Fejl: 404, hvis nummeret ikke findes, eller hvis der endnu ikke er indlæst data.
        API: GET /api/Dmr/GetVehicle/{registreringNummer}
        """)]
    public async Task<GetVehicleDmrResponseDto> GetVehicle(
        [Description("Registreringsnummeret (nummerpladen) uden mellemrum, fx AB12345. Store og små bogstaver er ligegyldige.")] string registreringNummer,
        CancellationToken cancellationToken)
    {
        var lookup = await dmrDatasetRepository.GetVehicleByRegistreringNummerAsync(registreringNummer, cancellationToken)
            ?? throw McpErrors.NotFound(
                $"Køretøjet med registreringsnummer {registreringNummer} findes ikke i det nyeste datasæt, eller der er endnu ikke indlæst data. Tjek stavningen (uden mellemrum), og se dmrDataFreshness med health_get.");
        return lookup.ToGetVehicleDmrResponseDto();
    }

    [McpServerTool(Name = "dmr_get_by_id", Title = "Hent et køretøj på dets faste id",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Henter præcis ét køretøj på Motorstyrelsens faste id (koeretoejIdent) i det nyeste DMR-datasæt og returnerer alle felter plus oplysninger om datasættet.
        Brug den, når du allerede har id'et, fx fra items[].koeretoejIdent i dmr_get_all eller vehicle.koeretoejIdent i dmr_get_vehicle. Id'et skifter ikke, når nummerpladen skifter, så det rammer altid det samme køretøj, også et afmeldt køretøj, hvis nummer nu sidder på et andet.
        Adgang: Alle nøgler (master-nøglen og udstedte nøgler).
        Fejl: 404, hvis id'et ikke findes, eller hvis der endnu ikke er indlæst data.
        API: GET /api/Dmr/GetById/{koeretoejIdent}
        """)]
    public async Task<GetByIdDmrResponseDto> GetById(
        [Description("Køretøjets faste id (koeretoejIdent), fx 9000000004563433. Findes i items[].koeretoejIdent i svaret fra GetAll og i vehicle.koeretoejIdent i svaret fra GetVehicle.")] string koeretoejIdent,
        CancellationToken cancellationToken)
    {
        var lookup = await dmrDatasetRepository.GetVehicleByKoeretoejIdentAsync(koeretoejIdent, cancellationToken)
            ?? throw McpErrors.NotFound(
                $"Køretøjet med id {koeretoejIdent} findes ikke i det nyeste datasæt, eller der er endnu ikke indlæst data. Find id'et i items[].koeretoejIdent med dmr_get_all eller i vehicle.koeretoejIdent med dmr_get_vehicle, og se dmrDataFreshness med health_get.");
        return lookup.ToGetByIdDmrResponseDto();
    }

    [McpServerTool(Name = "dmr_get_all", Title = "Søg efter køretøjer",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Søger efter køretøjer i det nyeste DMR-datasæt med filtre (AND) og returnerer én side med de felter, der skiller køretøjerne ad, plus totalCount og oplysninger om datasættet.
        Mindst ét af registreringNummer, stelNummer og maerkeNavn skal være sat. Er du i tvivl om stavemåden på et mærke, så find den med dmr_get_maerker først. Brug registreringNummer til alle køretøjer, der har haft en nummerplade (historikken), stelNummer til et VIN og maerkeNavn (starter med) sammen med modelNavn, status, koeretoejArtNavn og modelår for at finde og tælle en bestemt type køretøj. Hent flere med page. Hent alle felter for ét køretøj med dmr_get_by_id og koeretoejIdent.
        Et mærke kan give over en million træffere: indsnævr med status Registreret og art, og brug totalCount frem for at hente alle sider.
        Adgang: Alle nøgler (master-nøglen og udstedte nøgler).
        Fejl: 400, hvis ingen af de tre er sat, eller input er ugyldigt. 404, hvis der endnu ikke er indlæst data. Ingen træffere er ikke en fejl, men en tom liste.
        API: GET /api/Dmr/GetAll
        """)]
    public async Task<GetAllDmrResponseDto> GetAll(
        [Description("Filtre og paging.")] GetAllDmrRequestDto request,
        CancellationToken cancellationToken)
    {
        McpValidation.Validate(request);
        var result = await dmrDatasetRepository.SearchVehiclesAsync(request.ToSearchKoeretoejerDto(), cancellationToken)
            ?? throw McpErrors.NotFound("Der er endnu ikke indlæst et DMR-datasæt. Se dmrDataFreshness med health_get.");
        return result.ToGetAllDmrResponseDto();
    }

    [McpServerTool(Name = "dmr_get_maerker", Title = "Hent mærkelisten",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Returnerer mærkerne i det nyeste DMR-datasæt med antal køretøjer i alt (vehicleCount) og antal med status Registreret (registeredCount), flest registrerede først, plus totalCount og oplysninger om datasættet.
        Brug den til at finde den præcise stavemåde på et mærke, før du søger med dmr_get_all (fx VOLKSWAGEN og ikke VW), og til at svare på, hvor mange køretøjer et mærke har. Stavemåder, der kun adskiller sig ved store og små bogstaver, er samlet. Filtrér med maerkeNavn (starter med), og hent flere med page.
        Adgang: Alle nøgler (master-nøglen og udstedte nøgler).
        Fejl: 400 ved ugyldigt input. 404, hvis der endnu ikke er indlæst data. Ingen træffere er ikke en fejl, men en tom liste.
        API: GET /api/Dmr/GetMaerker
        """)]
    public async Task<GetMaerkerDmrResponseDto> GetMaerker(
        [Description("Filter og paging.")] GetMaerkerDmrRequestDto request,
        CancellationToken cancellationToken)
    {
        McpValidation.Validate(request);
        var result = await dmrDatasetRepository.GetMaerkerAsync(request.ToSearchMaerkerDto(), cancellationToken)
            ?? throw McpErrors.NotFound("Der er endnu ikke indlæst et DMR-datasæt. Se dmrDataFreshness med health_get.");
        return result.ToGetMaerkerDmrResponseDto();
    }
}
