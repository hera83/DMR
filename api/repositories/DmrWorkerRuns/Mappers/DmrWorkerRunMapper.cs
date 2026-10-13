using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.DmrWorkerRuns.Dtos;

namespace api.Repositories.DmrWorkerRuns.Mappers;

public static class DmrWorkerRunMapper
{
    public static readonly Expression<Func<DmrWorkerRun, DmrWorkerRunDto>> ToDtoExpression = x => new DmrWorkerRunDto
    {
        Id = x.Id,
        CreatedAt = x.CreatedAt,
        CompletedAt = x.CompletedAt,
        Succeeded = x.Succeeded,
        ErrorMessage = x.ErrorMessage,
        Message = x.Message,
        SourceFileName = x.SourceFileName,
        SourceFileModifiedAt = x.SourceFileModifiedAt
    };

    private static readonly Func<DmrWorkerRun, DmrWorkerRunDto> CompiledToDto = ToDtoExpression.Compile();

    public static DmrWorkerRunDto ToDto(this DmrWorkerRun entity) => CompiledToDto(entity);

    public static void ApplyTo(this CompleteDmrWorkerRunDto dto, DmrWorkerRun entity)
    {
        entity.CompletedAt = DateTime.UtcNow;
        entity.Succeeded = dto.Succeeded;
        entity.ErrorMessage = Truncate(dto.ErrorMessage, 2000);
        entity.Message = Truncate(dto.Message, 500);
        entity.SourceFileName = dto.SourceFileName;
        entity.SourceFileModifiedAt = dto.SourceFileModifiedAt;
    }

    private static string? Truncate(string? value, int maxLength) =>
        value is null || value.Length <= maxLength ? value : value[..maxLength];
}
