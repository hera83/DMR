using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.ApiKeys.Dtos;

namespace api.Repositories.ApiKeys.Mappers;

public static class ApiKeyMapper
{
    public static readonly Expression<Func<ApiKey, ApiKeyDto>> ToDtoExpression = x => new ApiKeyDto
    {
        Id = x.Id,
        Name = x.Name,
        ContactInfo = x.ContactInfo,
        KeyPreview = x.KeyPreview,
        IsActive = x.IsActive,
        ExpiresAt = x.ExpiresAt,
        RolledOverAt = x.RolledOverAt,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<ApiKey, ApiKeyDto> CompiledToDto = ToDtoExpression.Compile();

    public static ApiKeyDto ToDto(this ApiKey entity) => CompiledToDto(entity);

    public static ApiKey ToEntity(this CreateApiKeyDto dto) => new()
    {
        Name = dto.Name,
        ContactInfo = dto.ContactInfo,
        KeyHash = dto.KeyHash,
        KeyPreview = dto.KeyPreview,
        IsActive = true,
        ExpiresAt = dto.ExpiresAt
    };

    public static void ApplyTo(this UpdateApiKeyDto dto, ApiKey entity)
    {
        entity.Name = dto.Name;
        entity.ContactInfo = dto.ContactInfo;
        entity.IsActive = dto.IsActive;
        entity.ExpiresAt = dto.ExpiresAt;
    }

    public static void ApplyTo(this RolloverApiKeyDto dto, ApiKey entity)
    {
        entity.KeyHash = dto.KeyHash;
        entity.KeyPreview = dto.KeyPreview;
        entity.RolledOverAt = DateTime.UtcNow;
    }
}
