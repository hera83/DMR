namespace api.Repositories.Logs.Dtos;

public class LogDto
{
    public long Id { get; set; }
    public DateTime Timestamp { get; set; }
    public string Level { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Exception { get; set; }

    /// <summary>The event's structured properties as the sink stored them (JSON text).</summary>
    public string? Properties { get; set; }
}
