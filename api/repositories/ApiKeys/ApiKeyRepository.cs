using api.Data;
using api.Repositories.ApiKeys.Dtos;
using api.Repositories.ApiKeys.Interfaces;
using api.Repositories.ApiKeys.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.ApiKeys;

public class ApiKeyRepository(ApiDbContext dbContext) : IApiKeyRepository
{
    public Task<List<ApiKeyDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        dbContext.ApiKeys.AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Select(ApiKeyMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<ApiKeyDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.ApiKeys.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(ApiKeyMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<ApiKeyDto?> GetValidByHashAsync(string keyHash, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return dbContext.ApiKeys.AsNoTracking()
            .Where(x => x.KeyHash == keyHash && x.IsActive && (x.ExpiresAt == null || x.ExpiresAt > now))
            .Select(ApiKeyMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ApiKeyDto> CreateAsync(CreateApiKeyDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity();
        dbContext.ApiKeys.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<ApiKeyDto?> UpdateAsync(Guid id, UpdateApiKeyDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.ApiKeys.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<ApiKeyDto?> RolloverAsync(Guid id, RolloverApiKeyDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.ApiKeys.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.ApiKeys.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
}
