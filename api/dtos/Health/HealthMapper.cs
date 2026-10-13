using api.Managers.Health.Dtos;

namespace api.Dtos.Health;

public static class HealthMapper
{
    public static CheckHealthResponseDto ToCheckHealthResponseDto(this HealthDto health) => new()
    {
        Status = health.Status.ToString(),
        Timestamp = health.Timestamp,
        ResponseTimeMs = health.ResponseTimeMs,
        UptimeSeconds = health.UptimeSeconds,
        Environment = health.Environment,
        Version = health.Version,
        DmrDataFreshness = health.DmrDataFreshness?.ToDmrDataFreshnessDto(),
        ErrorMessage = health.ErrorMessage
    };

    public static DmrDataFreshnessDto ToDmrDataFreshnessDto(this Managers.Health.Dtos.DmrDataFreshnessDto freshness) => new()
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
