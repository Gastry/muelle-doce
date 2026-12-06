using System.Data;
using Microsoft.Data.SqlClient;

namespace MuelleDoce;

internal static class SqlMigration
{
    public static async Task Apply(string connectionString, int version, string file, CancellationToken ct)
    {
        await using var db = SqlConnections.Create(connectionString);
        await db.OpenAsync(ct);
        await using var tx = (SqlTransaction)await db.BeginTransactionAsync(ct);
        using var check = new SqlCommand("""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = 'MuelleDoce.Schema', @LockMode = 'Exclusive', @LockTimeout = 15000;
            IF @result < 0 THROW 51000, 'No se pudo bloquear la migración.', 1;
            IF OBJECT_ID('dbo.MD_Migrations','U') IS NULL
                CREATE TABLE dbo.MD_Migrations (Version int PRIMARY KEY, AppliedAt datetimeoffset NOT NULL);
            SELECT COUNT(*) FROM dbo.MD_Migrations WHERE Version = @version;
            """, db, tx);
        check.Parameters.Add("@version", SqlDbType.Int).Value = version;
        if ((int)(await check.ExecuteScalarAsync(ct))! == 0)
        {
            var assembly = typeof(SqlMigration).Assembly;
            var name = assembly.GetManifestResourceNames().Single(n => n.EndsWith("." + file, StringComparison.Ordinal));
            using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
            var sql = await reader.ReadToEndAsync(ct);
            using var migrate = new SqlCommand(sql + "\nINSERT INTO dbo.MD_Migrations VALUES (@version, SYSUTCDATETIME());", db, tx);
            migrate.Parameters.Add("@version", SqlDbType.Int).Value = version;
            await migrate.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
    }
}
