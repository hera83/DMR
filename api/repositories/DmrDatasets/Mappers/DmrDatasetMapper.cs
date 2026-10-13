using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.DmrDatasets.Dtos;

namespace api.Repositories.DmrDatasets.Mappers;

public static class DmrDatasetMapper
{
    public static readonly Expression<Func<DmrDataset, DmrDatasetDto>> ToDtoExpression = x => new DmrDatasetDto
    {
        Id = x.Id,
        SourceFileName = x.SourceFileName,
        SourceFileModifiedAt = x.SourceFileModifiedAt,
        DatabaseFileName = x.DatabaseFileName,
        CreatedAt = x.CreatedAt
    };

    private static readonly Func<DmrDataset, DmrDatasetDto> CompiledToDto = ToDtoExpression.Compile();

    public static DmrDatasetDto ToDto(this DmrDataset entity) => CompiledToDto(entity);

    public static DmrDataset ToEntity(this ImportDmrDatasetDto dto, string databaseFileName) => new()
    {
        SourceFileName = dto.SourceFileName,
        SourceFileModifiedAt = dto.SourceFileModifiedAt,
        DatabaseFileName = databaseFileName
    };
}
