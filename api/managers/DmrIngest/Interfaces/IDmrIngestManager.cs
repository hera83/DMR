namespace api.Managers.DmrIngest.Interfaces;

public interface IDmrIngestManager
{
    Task<bool> HasSucceededSinceAsync(DateTime since, CancellationToken cancellationToken = default);
    Task<bool> RunAsync(CancellationToken cancellationToken = default);
    Task EnsureIndexesAsync(CancellationToken cancellationToken = default);
}
