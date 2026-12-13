using api.Dtos.Keys;
using api.Infrastructure.Authentication;
using api.Repositories.ApiKeys.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

[ApiController]
[Route("api/[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
public class KeysController(IApiKeyRepository apiKeyRepository) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<GetAllKeysResponseDto>>> GetAll(CancellationToken cancellationToken)
    {
        var apiKeys = await apiKeyRepository.GetAllAsync(cancellationToken);
        return Ok(apiKeys.Select(x => x.ToGetAllKeysResponseDto()).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetByIdKeysResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var apiKey = await apiKeyRepository.GetByIdAsync(id, cancellationToken);
        if (apiKey is null)
        {
            return NotFound();
        }

        return Ok(apiKey.ToGetByIdKeysResponseDto());
    }

    /// <summary>Udsteder en ny nøgle. Den rå nøgle vises kun i dette svar.</summary>
    [HttpPost]
    public async Task<ActionResult<CreateKeysResponseDto>> Create(CreateKeysRequestDto request, CancellationToken cancellationToken)
    {
        var issued = await apiKeyRepository.CreateAsync(request.ToCreateApiKeyDto(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = issued.ApiKey.Id }, issued.ToCreateKeysResponseDto());
    }

    /// <summary>Overskriver navn, kontakt, aktiv-status og udløb. isActive = false spærrer nøglen.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateKeysResponseDto>> Update(Guid id, UpdateKeysRequestDto request, CancellationToken cancellationToken)
    {
        var apiKey = await apiKeyRepository.UpdateAsync(id, request.ToUpdateApiKeyDto(), cancellationToken);
        if (apiKey is null)
        {
            return NotFound();
        }

        return Ok(apiKey.ToUpdateKeysResponseDto());
    }

    /// <summary>Giver nøglen en ny værdi. Den gamle holder op med at virke med det samme, og den nye vises kun her.</summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<RolloverKeysResponseDto>> Rollover(Guid id, CancellationToken cancellationToken)
    {
        var issued = await apiKeyRepository.RolloverAsync(id, cancellationToken);
        if (issued is null)
        {
            return NotFound();
        }

        return Ok(issued.ToRolloverKeysResponseDto());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await apiKeyRepository.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
