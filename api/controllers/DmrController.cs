using api.Dtos.Dmr;
using api.Repositories.DmrDatasets.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>Vehicle lookups in the newest DMR dataset. Read-only; the dataset is kept up to date by DmrWorker.</summary>
[ApiController]
[Route("[controller]/[action]")]
public class DmrController(IDmrDatasetRepository dmrDatasetRepository) : ControllerBase
{
    /// <summary>Looks up a vehicle by Danish registration number (e.g. "AB12345"), case-insensitively. 404 if
    /// no dataset has been imported yet or the number is not in the current one.</summary>
    [HttpGet("{registreringNummer}")]
    public async Task<ActionResult<GetVehicleDmrResponseDto>> GetVehicle(string registreringNummer, CancellationToken cancellationToken)
    {
        var lookup = await dmrDatasetRepository.GetVehicleByRegistreringNummerAsync(registreringNummer, cancellationToken);
        if (lookup is null)
        {
            return NotFound();
        }

        return Ok(lookup.ToGetVehicleDmrResponseDto());
    }
}
