using api.Repositories.DmrDatasets.Dtos;

namespace api.Repositories.DmrDatasets.Interfaces;

public interface IDmrDatasetRepository
{
    Task<DmrDatasetDto?> GetLatestAsync(CancellationToken cancellationToken = default);
    Task<DmrDatasetImportResultDto> ImportAsync(ImportDmrDatasetDto dto, CancellationToken cancellationToken = default);
    Task<int> PruneAsync(int keep, CancellationToken cancellationToken = default);
    Task<bool> EnsureIndexesAsync(CancellationToken cancellationToken = default);
    Task<VehicleLookupDto?> GetVehicleByRegistreringNummerAsync(string registreringNummer, CancellationToken cancellationToken = default);
    Task<VehicleLookupDto?> GetVehicleByKoeretoejIdentAsync(string koeretoejIdent, CancellationToken cancellationToken = default);
    Task<KoeretoejSearchResultDto?> SearchVehiclesAsync(SearchKoeretoejerDto search, CancellationToken cancellationToken = default);
    Task<MaerkeSearchResultDto?> GetMaerkerAsync(SearchMaerkerDto search, CancellationToken cancellationToken = default);
}
