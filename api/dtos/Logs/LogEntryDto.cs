namespace api.Dtos.Logs;

public class LogEntryDto
{
    public long Id { get; set; }

    /// <summary>UTC.</summary>
    public DateTime Timestamp { get; set; }

    public string Level { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Exception { get; set; }

    /// <summary>Structured properties as JSON text, as the sink stored them.</summary>
    public string? Properties { get; set; }
}
