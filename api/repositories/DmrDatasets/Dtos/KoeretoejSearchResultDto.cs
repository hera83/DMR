namespace api.Repositories.DmrDatasets.Dtos;

public class KoeretoejSearchResultDto
{
    /// <summary>The dataset that was searched (always the newest).</summary>
    public DmrDatasetDto Dataset { get; set; } = new();

    public List<KoeretoejListItemDto> Items { get; set; } = [];

    /// <summary>All matches on every page.</summary>
    public int TotalCount { get; set; }

    public int Page { get; set; }
    public int PageSize { get; set; }
}
