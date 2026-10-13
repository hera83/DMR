namespace api.Dtos.Dmr;

public class GetVehicleDmrResponseDto
{
    /// <summary>The export file the current dataset was built from — tells how fresh the data is.</summary>
    public string DatasetSourceFileName { get; set; } = string.Empty;

    /// <summary>When Motorstyrelsen published the export (FTP modified date, UTC).</summary>
    public DateTime DatasetSourceFileModifiedAt { get; set; }

    /// <summary>When the dataset was imported (UTC).</summary>
    public DateTime DatasetCreatedAt { get; set; }

    public VehicleDto Vehicle { get; set; } = new();
}
