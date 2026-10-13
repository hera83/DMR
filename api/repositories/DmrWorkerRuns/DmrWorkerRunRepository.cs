using api.Data;
using api.Data.Models;
using api.Repositories.DmrWorkerRuns.Dtos;
using api.Repositories.DmrWorkerRuns.Interfaces;
using api.Repositories.DmrWorkerRuns.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.DmrWorkerRuns;

public class DmrWorkerRunRepository(ApiDbContext dbContext) : IDmrWorkerRunRepository
{
    public async Task<DmrWorkerRunDto> StartAsync(CancellationToken cancellationToken = default)
    {
        var entity = new DmrWorkerRun();
        dbContext.DmrWorkerRuns.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> CompleteAsync(Guid id, CompleteDmrWorkerRunDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.DmrWorkerRuns.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<bool> HasSucceededSinceAsync(DateTime since, CancellationToken cancellationToken = default) =>
        dbContext.DmrWorkerRuns.AsNoTracking()
            .AnyAsync(x => x.Succeeded == true && x.CompletedAt != null && x.CompletedAt >= since, cancellationToken);

    public Task<bool> HasActiveRunAsync(CancellationToken cancellationToken = default) =>
        dbContext.DmrWorkerRuns.AsNoTracking()
            .AnyAsync(x => x.CompletedAt == null, cancellationToken);
}
