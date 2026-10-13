using System.Globalization;
using api.Repositories.Logs.Dtos;
using Microsoft.Data.Sqlite;

namespace api.Repositories.Logs.Mappers;

public static class LogMapper
{
    /// <summary>The columns <see cref="ToDto"/> reads, in this order.</summary>
    public const string Columns = "id, Timestamp, Level, RenderedMessage, Exception, Properties";

    /// <summary>How the sink stores <c>Timestamp</c> (UTC). Fixed-width, so string comparison sorts correctly.</summary>
    public const string TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fff";

    public static LogDto ToDto(this SqliteDataReader reader) => new()
    {
        Id = reader.GetInt64(0),
        Timestamp = DateTime.SpecifyKind(
            DateTime.ParseExact(reader.GetString(1), TimestampFormat, CultureInfo.InvariantCulture),
            DateTimeKind.Utc),
        Level = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
        Message = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
        Exception = NullIfEmpty(reader, 4),
        Properties = NullIfEmpty(reader, 5)
    };

    private static string? NullIfEmpty(SqliteDataReader reader, int ordinal)
    {
        var value = reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
        return string.IsNullOrEmpty(value) ? null : value;
    }
}
