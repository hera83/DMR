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
        Brug den, når brugeren spørger om et køretøj med en nummerplade. Læs get_guide med topic dmr for felternes betydning. Dataene kan være op til en uge gamle (se datasetSourceFileModifiedAt).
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
}
