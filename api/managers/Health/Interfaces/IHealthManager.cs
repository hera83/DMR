using api.Managers.Health.Dtos;

namespace api.Managers.Health.Interfaces;

public interface IHealthManager
{
    Task<HealthDto> CheckAsync(CancellationToken cancellationToken = default);
}
