using System.ComponentModel;
using api.Dtos.Keys;
using api.Infrastructure.Authentication;
using api.Infrastructure.Mcp;
using api.Repositories.ApiKeys.Interfaces;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;

namespace api.Mcp.Tools;

[McpServerToolType]
public class KeysTools(IApiKeyRepository apiKeyRepository)
{
    [Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
    [McpServerTool(Name = "keys_get_all", Title = "Hent alle API-nøgler",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Henter alle udstedte API-nøgler sorteret efter navn, uden de rå nøgler (kun keyPreview).
        Brug den til at finde en nøgles id, før du henter, retter, ruller over eller sletter den.
        Adgang: Kun master-nøglen.
        Fejl: ingen forventede.
        API: GET /api/Keys/GetAll
        """)]
    public async Task<List<GetAllKeysResponseDto>> GetAll(CancellationToken cancellationToken)
    {
        var apiKeys = await apiKeyRepository.GetAllAsync(cancellationToken);
        return apiKeys.Select(x => x.ToGetAllKeysResponseDto()).ToList();
    }

    [Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
    [McpServerTool(Name = "keys_get_by_id", Title = "Hent én API-nøgle",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Henter én API-nøgle med alle felter, uden den rå nøgle (kun keyPreview).
        Find id'et med keys_get_all først. Hent nøglen før keys_update, så du kan sende de nuværende værdier med.
        Adgang: Kun master-nøglen.
        Fejl: 404, hvis id'et ikke findes.
        API: GET /api/Keys/GetById/{id}
        """)]
    public async Task<GetByIdKeysResponseDto> GetById(
        [Description("Nøglens id (GUID) fra keys_get_all.")] Guid id,
        CancellationToken cancellationToken)
    {
        var apiKey = await apiKeyRepository.GetByIdAsync(id, cancellationToken)
            ?? throw McpErrors.NotFound($"API-nøgle {id} findes ikke. Find gyldige id'er med keys_get_all.");
        return apiKey.ToGetByIdKeysResponseDto();
    }

    [Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
    [McpServerTool(Name = "keys_create", Title = "Opret en API-nøgle",
        ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Udsteder en ny API-nøgle og returnerer den rå nøgle i feltet key.
        Opretter en ny nøgle hver gang, også med det samme navn. Tjek med keys_get_all først, hvis modtageren måske allerede har en.
        Den rå nøgle vises kun denne ene gang og gemmes ikke. Giv den direkte til brugeren.
        Adgang: Kun master-nøglen.
        Fejl: 400 ved ugyldigt input.
        API: POST /api/Keys/Create
        """)]
    public async Task<CreateKeysResponseDto> Create(
        [Description("Den nye nøgle.")] CreateKeysRequestDto request,
        CancellationToken cancellationToken)
    {
        McpValidation.Validate(request);
        var issued = await apiKeyRepository.CreateAsync(request.ToCreateApiKeyDto(), cancellationToken);
        return issued.ToCreateKeysResponseDto();
    }

    [Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
    [McpServerTool(Name = "keys_update", Title = "Ret en API-nøgle",
        ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Retter navn, kontakt, aktiv-status og udløb på en API-nøgle.
        Overskriver alle felter, også dem der udelades, så hent nøglen med keys_get_by_id først og send de nuværende værdier med. isActive: false spærrer nøglen med det samme i både API'et og MCP.
        Adgang: Kun master-nøglen.
        Fejl: 400 ved ugyldigt input, 404, hvis id'et ikke findes.
        API: PUT /api/Keys/Update/{id}
        """)]
    public async Task<UpdateKeysResponseDto> Update(
        [Description("Nøglens id (GUID) fra keys_get_all.")] Guid id,
        [Description("Alle felter på nøglen.")] UpdateKeysRequestDto request,
        CancellationToken cancellationToken)
    {
        McpValidation.Validate(request);
        var apiKey = await apiKeyRepository.UpdateAsync(id, request.ToUpdateApiKeyDto(), cancellationToken)
            ?? throw McpErrors.NotFound($"API-nøgle {id} findes ikke. Find gyldige id'er med keys_get_all.");
        return apiKey.ToUpdateKeysResponseDto();
    }

    [Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
    [McpServerTool(Name = "keys_rollover", Title = "Rul en API-nøgle over",
        ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Giver en API-nøgle en ny værdi og returnerer den nye rå nøgle i feltet key.
        Find id'et med keys_get_all først. Den gamle værdi holder op med at virke med det samme, både i API'et og i MCP, så bekræft med brugeren før kaldet.
        Den rå nøgle vises kun denne ene gang. Giv den direkte til brugeren.
        Adgang: Kun master-nøglen.
        Fejl: 404, hvis id'et ikke findes.
        API: POST /api/Keys/Rollover/{id}
        """)]
    public async Task<RolloverKeysResponseDto> Rollover(
        [Description("Nøglens id (GUID) fra keys_get_all.")] Guid id,
        CancellationToken cancellationToken)
    {
        var issued = await apiKeyRepository.RolloverAsync(id, cancellationToken)
            ?? throw McpErrors.NotFound($"API-nøgle {id} findes ikke. Find gyldige id'er med keys_get_all.");
        return issued.ToRolloverKeysResponseDto();
    }

    [Authorize(Policy = AuthorizationPolicies.MasterKeyOnly)]
    [McpServerTool(Name = "keys_delete", Title = "Slet en API-nøgle",
        ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("""
        Sletter en API-nøgle permanent. Nøglen holder op med at virke med det samme.
        Kan ikke fortrydes. Bekræft med brugeren før kaldet. Vil brugeren bare spærre nøglen midlertidigt, så brug keys_update med isActive: false.
        Adgang: Kun master-nøglen.
        Fejl: 404, hvis id'et ikke findes.
        API: DELETE /api/Keys/Delete/{id}
        """)]
    public async Task<string> Delete(
        [Description("Nøglens id (GUID) fra keys_get_all.")] Guid id,
        CancellationToken cancellationToken) =>
        await apiKeyRepository.DeleteAsync(id, cancellationToken)
            ? $"API-nøgle {id} er slettet."
            : throw McpErrors.NotFound($"API-nøgle {id} findes ikke. Find gyldige id'er med keys_get_all.");
}
