using System.Text.Json;
using Portify.Core.Enums;
using Portify.Core.Interfaces;
using Portify.Core.Models;

namespace Portify.Infrastructure.Data;

/// <summary>
/// Repository SQLite della libreria Portify.
/// Tabella <c>apps</c>: una riga per ogni app portable registrata.
/// </summary>
public sealed class SqliteAppRepository : IAppRepository
{
    private readonly string _connectionString;

    public SqliteAppRepository(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
            throw new ArgumentException("Percorso database vuoto.", nameof(databasePath));

        var dir = Path.GetDirectoryName(databasePath);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
        _connectionString = $"Data Source={databasePath}";
        EnsureSchema();
    }

    private void EnsureSchema()
    {
        using var conn = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS apps (
                id TEXT PRIMARY KEY,
                name TEXT NOT NULL,
                version TEXT NOT NULL,
                publisher TEXT NOT NULL,
                description TEXT NOT NULL,
                category INTEGER NOT NULL,
                status INTEGER NOT NULL,
                icon_path TEXT NOT NULL,
                executable_path TEXT NOT NULL,
                default_arguments TEXT NOT NULL,
                package_path TEXT NOT NULL,
                size_bytes INTEGER NOT NULL,
                created_at TEXT NOT NULL,
                last_launched_at TEXT,
                updated_at TEXT NOT NULL,
                tags TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS idx_apps_name ON apps(name);
            CREATE INDEX IF NOT EXISTS idx_apps_category ON apps(category);
            """;
        cmd.ExecuteNonQuery();
    }

    public async Task<IReadOnlyList<PortableApp>> ListAsync(CancellationToken ct = default)
    {
        var result = new List<PortableApp>();
        using var conn = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM apps ORDER BY name COLLATE NOCASE";
        using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) result.Add(Map(r));
        return result;
    }

    public async Task<PortableApp?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        using var conn = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM apps WHERE id = @id";
        cmd.Parameters.AddWithValue("@id", id);
        using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<PortableApp> AddAsync(PortableApp app, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(app.Id)) app.Id = Guid.NewGuid().ToString("N");
        app.UpdatedAt = DateTime.UtcNow;

        using var conn = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO apps
              (id, name, version, publisher, description, category, status, icon_path,
               executable_path, default_arguments, package_path, size_bytes,
               created_at, last_launched_at, updated_at, tags)
            VALUES
              (@id, @name, @version, @publisher, @description, @category, @status, @icon_path,
               @executable_path, @default_arguments, @package_path, @size_bytes,
               @created_at, @last_launched_at, @updated_at, @tags)
            """;
        Bind(cmd, app);
        await cmd.ExecuteNonQueryAsync(ct);
        return app;
    }

    public async Task UpdateAsync(PortableApp app, CancellationToken ct = default)
    {
        app.UpdatedAt = DateTime.UtcNow;
        using var conn = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE apps SET
              name=@name, version=@version, publisher=@publisher, description=@description,
              category=@category, status=@status, icon_path=@icon_path,
              executable_path=@executable_path, default_arguments=@default_arguments,
              package_path=@package_path, size_bytes=@size_bytes,
              last_launched_at=@last_launched_at, updated_at=@updated_at, tags=@tags
            WHERE id=@id
            """;
        Bind(cmd, app);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task DeleteAsync(string id, CancellationToken ct = default)
    {
        using var conn = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM apps WHERE id=@id";
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyList<PortableApp>> SearchAsync(string? query, AppCategory? category, CancellationToken ct = default)
    {
        var result = new List<PortableApp>();
        using var conn = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        var sql = "SELECT * FROM apps WHERE 1=1";
        if (!string.IsNullOrWhiteSpace(query))
        {
            sql += " AND (name LIKE @q OR description LIKE @q)";
            cmd.Parameters.AddWithValue("@q", $"%{query}%");
        }
        if (category.HasValue)
        {
            sql += " AND category = @cat";
            cmd.Parameters.AddWithValue("@cat", (int)category.Value);
        }
        sql += " ORDER BY name COLLATE NOCASE";
        cmd.CommandText = sql;
        using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) result.Add(Map(r));
        return result;
    }

    public async Task UpdateStatusAsync(string id, AppStatus status, CancellationToken ct = default)
    {
        using var conn = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE apps SET status=@s, updated_at=@u WHERE id=@id";
        cmd.Parameters.AddWithValue("@s", (int)status);
        cmd.Parameters.AddWithValue("@u", DateTime.UtcNow.ToString("O"));
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task SetLastLaunchedAsync(string id, DateTime when, CancellationToken ct = default)
    {
        using var conn = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE apps SET last_launched_at=@t, updated_at=@u WHERE id=@id";
        cmd.Parameters.AddWithValue("@t", when.ToString("O"));
        cmd.Parameters.AddWithValue("@u", DateTime.UtcNow.ToString("O"));
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    // ---------- helpers ----------

    private static void Bind(Microsoft.Data.Sqlite.SqliteCommand cmd, PortableApp app)
    {
        cmd.Parameters.AddWithValue("@id", app.Id);
        cmd.Parameters.AddWithValue("@name", app.Name ?? string.Empty);
        cmd.Parameters.AddWithValue("@version", app.Version ?? string.Empty);
        cmd.Parameters.AddWithValue("@publisher", app.Publisher ?? string.Empty);
        cmd.Parameters.AddWithValue("@description", app.Description ?? string.Empty);
        cmd.Parameters.AddWithValue("@category", (int)app.Category);
        cmd.Parameters.AddWithValue("@status", (int)app.Status);
        cmd.Parameters.AddWithValue("@icon_path", app.IconPath ?? string.Empty);
        cmd.Parameters.AddWithValue("@executable_path", app.ExecutablePath ?? string.Empty);
        cmd.Parameters.AddWithValue("@default_arguments", app.DefaultArguments ?? string.Empty);
        cmd.Parameters.AddWithValue("@package_path", app.PackagePath ?? string.Empty);
        cmd.Parameters.AddWithValue("@size_bytes", app.SizeBytes);
        cmd.Parameters.AddWithValue("@created_at", app.CreatedAt.ToString("O"));
        cmd.Parameters.AddWithValue("@last_launched_at", (object?)app.LastLaunchedAt?.ToString("O") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@updated_at", app.UpdatedAt.ToString("O"));
        cmd.Parameters.AddWithValue("@tags", JsonSerializer.Serialize(app.Tags ?? new List<string>()));
    }

    private static PortableApp Map(Microsoft.Data.Sqlite.SqliteDataReader r)
    {
        return new PortableApp
        {
            Id = r.GetString(r.GetOrdinal("id")),
            Name = r.GetString(r.GetOrdinal("name")),
            Version = r.GetString(r.GetOrdinal("version")),
            Publisher = r.GetString(r.GetOrdinal("publisher")),
            Description = r.GetString(r.GetOrdinal("description")),
            Category = (AppCategory)r.GetInt32(r.GetOrdinal("category")),
            Status = (AppStatus)r.GetInt32(r.GetOrdinal("status")),
            IconPath = r.GetString(r.GetOrdinal("icon_path")),
            ExecutablePath = r.GetString(r.GetOrdinal("executable_path")),
            DefaultArguments = r.GetString(r.GetOrdinal("default_arguments")),
            PackagePath = r.GetString(r.GetOrdinal("package_path")),
            SizeBytes = r.GetInt64(r.GetOrdinal("size_bytes")),
            CreatedAt = DateTime.Parse(r.GetString(r.GetOrdinal("created_at")), null, System.Globalization.DateTimeStyles.RoundtripKind),
            LastLaunchedAt = r.IsDBNull(r.GetOrdinal("last_launched_at"))
                ? null
                : DateTime.Parse(r.GetString(r.GetOrdinal("last_launched_at")), null, System.Globalization.DateTimeStyles.RoundtripKind),
            UpdatedAt = DateTime.Parse(r.GetString(r.GetOrdinal("updated_at")), null, System.Globalization.DateTimeStyles.RoundtripKind),
            Tags = JsonSerializer.Deserialize<List<string>>(r.GetString(r.GetOrdinal("tags"))) ?? new()
        };
    }
}
