using api.Managers.Health.Dtos;
using ManagerDmrDataFreshnessDto = api.Managers.Health.Dtos.DmrDataFreshnessDto;

namespace api.Dtos.Health;

public static class HealthMapper
{
    public static GetHealthResponseDto ToGetHealthResponseDto(this HealthDto health) => new()
    {
        Status = health.Status.ToString(),
        TimestampUtc = health.Timestamp,
        ResponseTimeMs = health.ResponseTimeMs,
        UptimeSeconds = health.UptimeSeconds,
        Environment = health.Environment,
        Version = health.Version,
        DmrDataFreshness = health.DmrDataFreshness?.ToDmrDataFreshnessDto(),
        ErrorMessage = health.ErrorMessage
    };

    public static DmrDataFreshnessDto ToDmrDataFreshnessDto(this ManagerDmrDataFreshnessDto freshness) => new()
    {
        Status = freshness.Status.ToString(),
        Message = freshness.Message,
        SourceFileName = freshness.SourceFileName,
        SourceFileModifiedAt = freshness.SourceFileModifiedAt,
        DatasetCreatedAt = freshness.DatasetCreatedAt,
        AgeInDays = freshness.AgeInDays,
        IngestInProgress = freshness.IngestInProgress
    };
}
