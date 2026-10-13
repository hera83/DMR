namespace api.Dtos.Logs;

public class SearchLogsResponseDto
{
    /// <summary>Matching rows across all pages.</summary>
    public int TotalCount { get; set; }

    public int Page { get; set; }
    public int PageSize { get; set; }

    /// <summary>Newest first.</summary>
    public List<LogEntryDto> Items { get; set; } = [];
}
