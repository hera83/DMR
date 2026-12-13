namespace api.Repositories.DmrDatasets.Dtos;

/// <summary>One make in the brand summary. Spellings that only differ in case are one make.</summary>
public class MaerkeDto
{
    public string MaerkeNavn { get; set; } = string.Empty;

    /// <summary>All vehicles with the make, whatever their status.</summary>
    public int VehicleCount { get; set; }

    /// <summary>Vehicles with the make and status Registreret.</summary>
    public int RegisteredCount { get; set; }
}
