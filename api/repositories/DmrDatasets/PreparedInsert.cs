using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace api.Repositories.DmrDatasets;

/// <summary>
/// One prepared INSERT on the connection's native SQLite handle, with values bound by position. Through a
/// <see cref="SqliteCommand"/> every value is matched to its parameter by name twice per row (in the parameter
/// collection and again inside SQLite); with ~110 columns per vehicle that was ~75 % of the import's write time.
/// Here each name is resolved to its position once. Runs inside whatever transaction is open on the connection.
/// Only for <see cref="VehicleBatchWriter"/>'s single writer thread. Stores values exactly like
/// Microsoft.Data.Sqlite does: text, INTEGER (bool as 1/0), REAL or NULL.
/// </summary>
internal sealed class PreparedInsert : IDisposable
{
    private readonly sqlite3 _db;
    private readonly sqlite3_stmt _statement;
    private readonly Dictionary<string, int> _positions = new(StringComparer.Ordinal);

    public PreparedInsert(SqliteConnection connection, string sql)
    {
        _db = connection.Handle ?? throw new InvalidOperationException("The connection must be open.");
        Check(raw.sqlite3_prepare_v2(_db, sql, out _statement));
        for (var position = 1; position <= raw.sqlite3_bind_parameter_count(_statement); position++)
            _positions.Add(raw.sqlite3_bind_parameter_name(_statement, position).utf8_to_string(), position);
    }

    public void Set(string name, string? value) => Check(value is null
        ? raw.sqlite3_bind_null(_statement, _positions[name])
        : raw.sqlite3_bind_text(_statement, _positions[name], value));

    public void Set(string name, long? value) => Check(value is null
        ? raw.sqlite3_bind_null(_statement, _positions[name])
        : raw.sqlite3_bind_int64(_statement, _positions[name], value.Value));

    public void Set(string name, int? value) => Set(name, (long?)value);

    public void Set(string name, bool? value) => Set(name, value.HasValue ? (value.Value ? 1L : 0L) : (long?)null);

    public void Set(string name, double? value) => Check(value is null
        ? raw.sqlite3_bind_null(_statement, _positions[name])
        : raw.sqlite3_bind_double(_statement, _positions[name], value.Value));

    public void Execute()
    {
        try
        {
            var rc = raw.sqlite3_step(_statement);
            if (rc != raw.SQLITE_DONE)
                SqliteException.ThrowExceptionForRC(rc, _db);
        }
        finally
        {
            raw.sqlite3_reset(_statement);
            // So a value from the previous row can never be written by mistake.
            raw.sqlite3_clear_bindings(_statement);
        }
    }

    public void Dispose() => _statement.Dispose();

    private void Check(int rc) => SqliteException.ThrowExceptionForRC(rc, _db);
}
