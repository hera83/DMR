using System.ComponentModel;
using api.Dtos.Dmr;
using api.Repositories.DmrDatasets.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>Opslag af køretøjer i det nyeste DMR-datasæt. Kun læsning. DmrWorker holder datasættet opdateret.</summary>
[ApiController]
[Route("api/[controller]/[action]")]
public class DmrController(IDmrDatasetRepository dmrDatasetRepository) : ControllerBase
{
    /// <summary>Slår et køretøj op på registreringsnummer (store og små bogstaver er ligegyldige). Har nummeret siddet
    /// på flere køretøjer, returneres det aktive (status Registreret og nummeret ikke udløbet), ellers det, der havde
    /// nummeret senest. 404, hvis nummeret ikke findes, eller hvis der endnu ikke er indlæst et datasæt.</summary>
    [HttpGet("{registreringNummer}")]
    public async Task<ActionResult<GetVehicleDmrResponseDto>> GetVehicle(
        [Description("Registreringsnummeret (nummerpladen) uden mellemrum, fx AB12345. Store og små bogstaver er ligegyldige.")] string registreringNummer,
        CancellationToken cancellationToken)
    {
        var lookup = await dmrDatasetRepository.GetVehicleByRegistreringNummerAsync(registreringNummer, cancellationToken);
        if (lookup is null)
        {
            return NotFound();
        }

        return Ok(lookup.ToGetVehicleDmrResponseDto());
    }
}
