using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Logs;

/// <summary>Every filter is optional; they combine with AND.</summary>
public class SearchLogsRequestDto
{
    /// <summary>Repeat per level, e.g. <c>?levels=Warning&amp;levels=Error</c>. Matched case-insensitively.</summary>
    public List<string> Levels { get; set; } = [];

    /// <summary>Inclusive, UTC.</summary>
    public DateTime? From { get; set; }

    /// <summary>Inclusive, UTC.</summary>
    public DateTime? To { get; set; }

    /// <summary>Substring match against the message and the exception text.</summary>
    [StringLength(500)]
    public string? SearchText { get; set; }

    public bool? HasException { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 500)]
    public int PageSize { get; set; } = 50;
}
