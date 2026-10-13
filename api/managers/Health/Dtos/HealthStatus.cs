namespace api.Managers.Health.Dtos;

public enum HealthStatus
{
    Healthy,

    /// <summary>Needs attention, but the API itself works (e.g. the weekly DMR update is a little late).</summary>
    Warning,

    /// <summary>A check failed, the data is stale, or the check itself threw.</summary>
    Unhealthy
}
