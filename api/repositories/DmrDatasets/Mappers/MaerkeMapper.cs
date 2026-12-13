using api.Repositories.DmrDatasets.Dtos;
using Microsoft.Data.Sqlite;

namespace api.Repositories.DmrDatasets.Mappers;

public static class MaerkeMapper
{
    /// <summary>The brand summary's columns, in the order <see cref="ToMaerkeDto"/> reads them.</summary>
    public const string Columns = "MaerkeNavn, VehicleCount, RegisteredCount";

    public static MaerkeDto ToMaerkeDto(this SqliteDataReader reader) => new()
    {
        MaerkeNavn = reader.GetString(0),
        VehicleCount = reader.GetInt32(1),
        RegisteredCount = reader.GetInt32(2)
    };
}
