namespace api.Managers.Health.Dtos;

public class HealthDto
{
    /// <summary>The worst of the individual checks, or Unhealthy if the check itself threw.</summary>
    public HealthStatus Status { get; set; }

    public DateTime Timestamp { get; set; }
    public double ResponseTimeMs { get; set; }
    public double UptimeSeconds { get; set; }
    public string Environment { get; set; } = string.Empty;
    public string? Version { get; set; }

    /// <summary>Null only if the check threw before it could run (see <see cref="ErrorMessage"/>).</summary>
    public DmrDataFreshnessDto? DmrDataFreshness { get; set; }

    public string? ErrorMessage { get; set; }
}
