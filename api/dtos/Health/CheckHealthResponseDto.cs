namespace api.Dtos.Health;

public class CheckHealthResponseDto
{
    /// <summary>"Healthy", "Warning" or "Unhealthy". The endpoint answers 503 for "Unhealthy", otherwise 200.</summary>
    public string Status { get; set; } = string.Empty;

    public DateTime Timestamp { get; set; }
    public double ResponseTimeMs { get; set; }
    public double UptimeSeconds { get; set; }
    public string Environment { get; set; } = string.Empty;
    public string? Version { get; set; }
    public DmrDataFreshnessDto? DmrDataFreshness { get; set; }

    /// <summary>Set only if the health check itself failed (e.g. the database could not be read).</summary>
    public string? ErrorMessage { get; set; }
}
