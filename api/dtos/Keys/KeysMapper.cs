using api.Repositories.ApiKeys.Dtos;

namespace api.Dtos.Keys;

public static class KeysMapper
{
    public static CreateApiKeyDto ToCreateApiKeyDto(this CreateKeysRequestDto request, string keyHash, string keyPreview) => new()
    {
        Name = request.Name,
        ContactInfo = request.ContactInfo,
        KeyHash = keyHash,
        KeyPreview = keyPreview,
        ExpiresAt = request.ExpiresAt
    };

    public static UpdateApiKeyDto ToUpdateApiKeyDto(this UpdateKeysRequestDto request) => new()
    {
        Name = request.Name,
        ContactInfo = request.ContactInfo,
        IsActive = request.IsActive,
        ExpiresAt = request.ExpiresAt
    };

    public static RolloverApiKeyDto ToRolloverApiKeyDto(string keyHash, string keyPreview) => new()
    {
        KeyHash = keyHash,
        KeyPreview = keyPreview
    };

    public static CreateKeysResponseDto ToCreateKeysResponseDto(this ApiKeyDto apiKey, string rawKey) => new()
    {
        Id = apiKey.Id,
        Name = apiKey.Name,
        ContactInfo = apiKey.ContactInfo,
        ApiKey = rawKey,
        KeyPreview = apiKey.KeyPreview,
        ExpiresAt = apiKey.ExpiresAt,
        CreatedAt = apiKey.CreatedAt
    };

    public static RolloverKeysResponseDto ToRolloverKeysResponseDto(this ApiKeyDto apiKey, string rawKey) => new()
    {
        Id = apiKey.Id,
        Name = apiKey.Name,
        ApiKey = rawKey,
        KeyPreview = apiKey.KeyPreview,
        IsActive = apiKey.IsActive,
        ExpiresAt = apiKey.ExpiresAt,
        RolledOverAt = apiKey.RolledOverAt
    };

    public static GetAllKeysResponseDto ToGetAllKeysResponseDto(this ApiKeyDto apiKey) => new()
    {
        Id = apiKey.Id,
        Name = apiKey.Name,
        ContactInfo = apiKey.ContactInfo,
        KeyPreview = apiKey.KeyPreview,
        IsActive = apiKey.IsActive,
        ExpiresAt = apiKey.ExpiresAt,
        RolledOverAt = apiKey.RolledOverAt,
        CreatedAt = apiKey.CreatedAt,
        UpdatedAt = apiKey.UpdatedAt
    };

    public static GetByIdKeysResponseDto ToGetByIdKeysResponseDto(this ApiKeyDto apiKey) => new()
    {
        Id = apiKey.Id,
        Name = apiKey.Name,
        ContactInfo = apiKey.ContactInfo,
        KeyPreview = apiKey.KeyPreview,
        IsActive = apiKey.IsActive,
        ExpiresAt = apiKey.ExpiresAt,
        RolledOverAt = apiKey.RolledOverAt,
        CreatedAt = apiKey.CreatedAt,
        UpdatedAt = apiKey.UpdatedAt
    };

    public static UpdateKeysResponseDto ToUpdateKeysResponseDto(this ApiKeyDto apiKey) => new()
    {
        Id = apiKey.Id,
        Name = apiKey.Name,
        ContactInfo = apiKey.ContactInfo,
        KeyPreview = apiKey.KeyPreview,
        IsActive = apiKey.IsActive,
        ExpiresAt = apiKey.ExpiresAt,
        RolledOverAt = apiKey.RolledOverAt,
        CreatedAt = apiKey.CreatedAt,
        UpdatedAt = apiKey.UpdatedAt
    };
}
