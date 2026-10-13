using api.Dtos.Keys;
using api.Infrastructure.Authentication;
using api.Repositories.ApiKeys.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>Administers standard API keys. Master key only.</summary>
[ApiController]
[Route("[controller]/[action]")]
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

    /// <summary>Issues a new key. The raw key is returned only in this response.</summary>
    [HttpPost]
    public async Task<ActionResult<CreateKeysResponseDto>> Create(CreateKeysRequestDto request, CancellationToken cancellationToken)
    {
        var rawKey = ApiKeyGenerator.GenerateKey();
        var apiKey = await apiKeyRepository.CreateAsync(
            request.ToCreateApiKeyDto(ApiKeyGenerator.Hash(rawKey), ApiKeyGenerator.Preview(rawKey)), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = apiKey.Id }, apiKey.ToCreateKeysResponseDto(rawKey));
    }

    /// <summary>Updates name, contact info, active flag and expiry. Set <c>isActive</c> to false to block a key.</summary>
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

    /// <summary>Gives the key a new secret. The old raw key stops working immediately; the new one is returned only here.</summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<RolloverKeysResponseDto>> Rollover(Guid id, CancellationToken cancellationToken)
    {
        var rawKey = ApiKeyGenerator.GenerateKey();
        var apiKey = await apiKeyRepository.RolloverAsync(
            id, KeysMapper.ToRolloverApiKeyDto(ApiKeyGenerator.Hash(rawKey), ApiKeyGenerator.Preview(rawKey)), cancellationToken);
        if (apiKey is null)
        {
            return NotFound();
        }

        return Ok(apiKey.ToRolloverKeysResponseDto(rawKey));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await apiKeyRepository.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
