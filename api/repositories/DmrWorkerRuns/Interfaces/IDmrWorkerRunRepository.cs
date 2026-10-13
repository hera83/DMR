using api.Repositories.DmrWorkerRuns.Dtos;

namespace api.Repositories.DmrWorkerRuns.Interfaces;

public interface IDmrWorkerRunRepository
{
    Task<DmrWorkerRunDto> StartAsync(CancellationToken cancellationToken = default);
    Task<bool> CompleteAsync(Guid id, CompleteDmrWorkerRunDto dto, CancellationToken cancellationToken = default);
    Task<bool> HasSucceededSinceAsync(DateTime since, CancellationToken cancellationToken = default);
    Task<bool> HasActiveRunAsync(CancellationToken cancellationToken = default);
}
