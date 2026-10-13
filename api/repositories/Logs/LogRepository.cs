using System.Globalization;
using api.Infrastructure.Logging;
using api.Repositories.Logs.Dtos;
using api.Repositories.Logs.Interfaces;
using api.Repositories.Logs.Mappers;
using Microsoft.Data.Sqlite;

namespace api.Repositories.Logs;

/// <summary>Read-only, parameterised queries against <c>log.db</c>. Never writes — only Serilog and LogCleanupWorker do.</summary>
public class LogRepository(LogDatabaseSettings settings) : ILogRepository
{
    private const int DefaultPageSize = 50;
    private const int MaxPageSize = 500;

    public async Task<LogPageDto> SearchAsync(SearchLogsDto dto, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, dto.Page);
        var pageSize = Math.Clamp(dto.PageSize <= 0 ? DefaultPageSize : dto.PageSize, 1, MaxPageSize);
        var result = new LogPageDto { Page = page, PageSize = pageSize };

        if (!File.Exists(settings.DatabasePath))
        {
            return result;
        }

        var whereClauses = new List<string>();
        var parameters = new List<(string Name, object Value)>();

        if (dto.Levels.Count > 0)
        {
            var placeholders = new List<string>();
            for (var i = 0; i < dto.Levels.Count; i++)
            {
                placeholders.Add($"@level{i}");
                parameters.Add(($"@level{i}", dto.Levels[i]));
            }
            whereClauses.Add($"Level COLLATE NOCASE IN ({string.Join(", ", placeholders)})");
        }

        if (dto.From is { } from)
        {
            whereClauses.Add("Timestamp >= @from");
            parameters.Add(("@from", from.ToUniversalTime().ToString(LogMapper.TimestampFormat, CultureInfo.InvariantCulture)));
        }

        if (dto.To is { } to)
        {
            whereClauses.Add("Timestamp <= @to");
            parameters.Add(("@to", to.ToUniversalTime().ToString(LogMapper.TimestampFormat, CultureInfo.InvariantCulture)));
        }

        if (!string.IsNullOrWhiteSpace(dto.SearchText))
        {
            whereClauses.Add("(RenderedMessage LIKE @searchText OR Exception LIKE @searchText)");
            parameters.Add(("@searchText", $"%{dto.SearchText}%"));
        }

        if (dto.HasException is { } hasException)
        {
            whereClauses.Add(hasException
                ? "(Exception IS NOT NULL AND Exception <> '')"
                : "(Exception IS NULL OR Exception = '')");
        }

        var whereSql = whereClauses.Count > 0 ? $"WHERE {string.Join(" AND ", whereClauses)}" : string.Empty;

        await using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = settings.DatabasePath,
            Mode = SqliteOpenMode.ReadOnly
        }.ToString());
        await connection.OpenAsync(cancellationToken);

        // The sink may be mid-write; wait for its lock instead of failing with "database is locked".
        await using (var pragma = connection.CreateCommand())
        {
            pragma.CommandText = "PRAGMA busy_timeout = 5000;";
            await pragma.ExecuteNonQueryAsync(cancellationToken);
        }

        if (!await TableExistsAsync(connection, cancellationToken))
        {
            return result;
        }

        await using (var countCommand = CreateCommand(connection, $"SELECT COUNT(*) FROM {settings.TableName} {whereSql}", parameters))
        {
            result.TotalCount = Convert.ToInt32(await countCommand.ExecuteScalarAsync(cancellationToken));
        }

        await using var selectCommand = CreateCommand(connection, $"""
            SELECT {LogMapper.Columns}
            FROM {settings.TableName}
            {whereSql}
            ORDER BY Timestamp DESC, id DESC
            LIMIT @pageSize OFFSET @offset
            """, parameters);
        selectCommand.Parameters.AddWithValue("@pageSize", pageSize);
        selectCommand.Parameters.AddWithValue("@offset", (page - 1) * pageSize);

        await using var reader = await selectCommand.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            result.Items.Add(reader.ToDto());
        }

        return result;
    }

    /// <summary>The sink creates the table on its first write, so a fresh log.db may not have it yet.</summary>
    private async Task<bool> TableExistsAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = CreateCommand(connection, "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = @name", [("@name", settings.TableName)]);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) > 0;
    }

    private static SqliteCommand CreateCommand(SqliteConnection connection, string commandText, IEnumerable<(string Name, object Value)> parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = commandText;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }
        return command;
    }
}
