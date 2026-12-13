using api.Repositories.ApiKeys.Dtos;

namespace api.Dtos.Keys;

public static class KeysMapper
{
    public static CreateApiKeyDto ToCreateApiKeyDto(this CreateKeysRequestDto request) => new()
    {
        Name = request.Name,
        ContactName = request.ContactName,
        ContactNote = request.ContactNote,
        ExpiresAt = request.ExpiresAt
    };

    public static UpdateApiKeyDto ToUpdateApiKeyDto(this UpdateKeysRequestDto request) => new()
    {
        Name = request.Name,
        IsActive = request.IsActive,
        ContactName = request.ContactName,
        ContactNote = request.ContactNote,
        ExpiresAt = request.ExpiresAt
    };

    public static GetAllKeysResponseDto ToGetAllKeysResponseDto(this ApiKeyDto apiKey) => new()
    {
        Id = apiKey.Id,
        Name = apiKey.Name,
        KeyPreview = apiKey.KeyPreview,
        IsActive = apiKey.IsActive,
        ContactName = apiKey.ContactName,
        ContactNote = apiKey.ContactNote,
        ExpiresAt = apiKey.ExpiresAt,
        RolledOverAt = apiKey.RolledOverAt,
        CreatedAt = apiKey.CreatedAt,
        UpdatedAt = apiKey.UpdatedAt
    };

    public static GetByIdKeysResponseDto ToGetByIdKeysResponseDto(this ApiKeyDto apiKey) => new()
    {
        Id = apiKey.Id,
        Name = apiKey.Name,
        KeyPreview = apiKey.KeyPreview,
        IsActive = apiKey.IsActive,
        ContactName = apiKey.ContactName,
        ContactNote = apiKey.ContactNote,
        ExpiresAt = apiKey.ExpiresAt,
        RolledOverAt = apiKey.RolledOverAt,
        CreatedAt = apiKey.CreatedAt,
        UpdatedAt = apiKey.UpdatedAt
    };

    public static UpdateKeysResponseDto ToUpdateKeysResponseDto(this ApiKeyDto apiKey) => new()
    {
        Id = apiKey.Id,
        Name = apiKey.Name,
        KeyPreview = apiKey.KeyPreview,
        IsActive = apiKey.IsActive,
        ContactName = apiKey.ContactName,
        ContactNote = apiKey.ContactNote,
        ExpiresAt = apiKey.ExpiresAt,
        RolledOverAt = apiKey.RolledOverAt,
        CreatedAt = apiKey.CreatedAt,
        UpdatedAt = apiKey.UpdatedAt
    };

    public static CreateKeysResponseDto ToCreateKeysResponseDto(this IssuedApiKeyDto issued) => new()
    {
        Id = issued.ApiKey.Id,
        Name = issued.ApiKey.Name,
        Key = issued.RawKey,
        KeyPreview = issued.ApiKey.KeyPreview,
        IsActive = issued.ApiKey.IsActive,
        ContactName = issued.ApiKey.ContactName,
        ContactNote = issued.ApiKey.ContactNote,
        ExpiresAt = issued.ApiKey.ExpiresAt,
        CreatedAt = issued.ApiKey.CreatedAt
    };

    public static RolloverKeysResponseDto ToRolloverKeysResponseDto(this IssuedApiKeyDto issued) => new()
    {
        Id = issued.ApiKey.Id,
        Name = issued.ApiKey.Name,
        Key = issued.RawKey,
        KeyPreview = issued.ApiKey.KeyPreview,
        IsActive = issued.ApiKey.IsActive,
        ExpiresAt = issued.ApiKey.ExpiresAt,
        RolledOverAt = issued.ApiKey.RolledOverAt
    };
}
