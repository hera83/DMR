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
    /// nummeret senest. Alle køretøjer, der har haft nummeret, findes med GetAll. 404, hvis nummeret ikke findes,
    /// eller hvis der endnu ikke er indlæst et datasæt.</summary>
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

    /// <summary>Søger efter køretøjer med filtre og paging. Mindst ét af registreringNummer, stelNummer og maerkeNavn
    /// skal være sat (ellers 400), for kun de tre har et indeks. Svaret har de felter, der skiller køretøjerne ad. Alle
    /// felter for ét køretøj hentes med GetById. 404, hvis der endnu ikke er indlæst et datasæt. Ingen træffere giver
    /// 200 med en tom liste.</summary>
    [HttpGet]
    public async Task<ActionResult<GetAllDmrResponseDto>> GetAll([FromQuery] GetAllDmrRequestDto request, CancellationToken cancellationToken)
    {
        var result = await dmrDatasetRepository.SearchVehiclesAsync(request.ToSearchKoeretoejerDto(), cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result.ToGetAllDmrResponseDto());
    }

    /// <summary>Mærkelisten: alle mærker i det nyeste datasæt med antal køretøjer i alt og antal registrerede, flest
    /// registrerede først. Brug den til at finde den stavemåde, GetAll skal have i maerkeNavn. 404, hvis der endnu ikke
    /// er indlæst et datasæt.</summary>
    [HttpGet]
    public async Task<ActionResult<GetMaerkerDmrResponseDto>> GetMaerker([FromQuery] GetMaerkerDmrRequestDto request, CancellationToken cancellationToken)
    {
        var result = await dmrDatasetRepository.GetMaerkerAsync(request.ToSearchMaerkerDto(), cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result.ToGetMaerkerDmrResponseDto());
    }

    /// <summary>Henter ét køretøj på Motorstyrelsens faste id (koeretoejIdent), som ikke skifter, når nummerpladen
    /// skifter. 404, hvis id'et ikke findes, eller hvis der endnu ikke er indlæst et datasæt.</summary>
    [HttpGet("{koeretoejIdent}")]
    public async Task<ActionResult<GetByIdDmrResponseDto>> GetById(
        [Description("Køretøjets faste id (koeretoejIdent), fx 9000000004563433. Findes i items[].koeretoejIdent i svaret fra GetAll og i vehicle.koeretoejIdent i svaret fra GetVehicle.")] string koeretoejIdent,
        CancellationToken cancellationToken)
    {
        var lookup = await dmrDatasetRepository.GetVehicleByKoeretoejIdentAsync(koeretoejIdent, cancellationToken);
        if (lookup is null)
        {
            return NotFound();
        }

        return Ok(lookup.ToGetByIdDmrResponseDto());
    }
}
