using Microsoft.EntityFrameworkCore;
using Npgsql;
using Microsoft.EntityFrameworkCore.Storage;

namespace Cruce.Server.Data;

public static class DatabaseMigration
{
    public static async Task ApplyAsync(CruceDb db, CancellationToken ct = default)
    {
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(842731);", ct);
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TABLE IF NOT EXISTS cruce_migrations (name text PRIMARY KEY, applied_at timestamptz NOT NULL DEFAULT now());
                """, ct);
            var assembly = typeof(DatabaseMigration).Assembly;
            foreach (var name in assembly.GetManifestResourceNames().Where(x => x.EndsWith(".sql")).Order())
            {
                await using var query = new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM cruce_migrations WHERE name = @name)",
                    (NpgsqlConnection)db.Database.GetDbConnection(), (NpgsqlTransaction)tx.GetDbTransaction());
                query.Parameters.AddWithValue("name", name);
                if ((bool)(await query.ExecuteScalarAsync(ct))!) continue;
                using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
                await using var migration = new NpgsqlCommand(await reader.ReadToEndAsync(ct),
                    (NpgsqlConnection)db.Database.GetDbConnection(), (NpgsqlTransaction)tx.GetDbTransaction());
                await migration.ExecuteNonQueryAsync(ct);
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO cruce_migrations (name) VALUES ({name})", ct);
            }
            await tx.CommitAsync(ct);
        }
        finally { await db.Database.CloseConnectionAsync(); }
    }
}
