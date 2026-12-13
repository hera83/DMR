namespace api.Repositories.DmrDatasets.Dtos;

public class MaerkeSearchResultDto
{
    /// <summary>The dataset the summary is from (always the newest).</summary>
    public DmrDatasetDto Dataset { get; set; } = new();

    /// <summary>Most registered vehicles first, then by name.</summary>
    public List<MaerkeDto> Items { get; set; } = [];

    /// <summary>All matching makes on every page.</summary>
    public int TotalCount { get; set; }

    public int Page { get; set; }
    public int PageSize { get; set; }
}
