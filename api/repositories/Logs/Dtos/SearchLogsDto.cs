namespace api.Repositories.Logs.Dtos;

public class SearchLogsDto
{
    /// <summary>Matched case-insensitively. Empty means every level.</summary>
    public List<string> Levels { get; set; } = [];

    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    /// <summary>Substring match against the rendered message and the exception text.</summary>
    public string? SearchText { get; set; }

    public bool? HasException { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}
