namespace api.Repositories.DmrDatasets.Dtos;

public class VehicleLookupDto
{
    /// <summary>The dataset the vehicle was found in (always the newest).</summary>
    public DmrDatasetDto Dataset { get; set; } = new();

    public KoeretoejDto Koeretoej { get; set; } = new();
}
