using System.Data;
using Microsoft.Data.SqlClient;

namespace MuelleDoce;

public sealed class ReceptionStore(string connectionString, TimeProvider clock)
{
    public async Task Initialize(CancellationToken ct = default)
    {
        await using var db = new SqlConnection(connectionString);
        await db.OpenAsync(ct);
        using var tx = db.BeginTransaction();
        using var lockSchema = new SqlCommand("""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = 'MuelleDoce.Schema', @LockMode = 'Exclusive', @LockTimeout = 15000;
            IF @result < 0 THROW 51000, 'No se pudo bloquear la migración.', 1;
            IF OBJECT_ID('dbo.MD_Migrations','U') IS NULL
                CREATE TABLE dbo.MD_Migrations (Version int PRIMARY KEY, AppliedAt datetimeoffset NOT NULL);
            SELECT COUNT(*) FROM dbo.MD_Migrations WHERE Version = 1;
            """, db, tx);
        if ((int)(await lockSchema.ExecuteScalarAsync(ct))! == 0)
        {
            var assembly = typeof(ReceptionStore).Assembly;
            var name = assembly.GetManifestResourceNames().Single(n => n.EndsWith(".001_Recepciones.sql"));
            using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
            var sql = await reader.ReadToEndAsync(ct);
            using var migrate = new SqlCommand(sql + "\nINSERT INTO dbo.MD_Migrations VALUES (1, SYSUTCDATETIME());", db, tx);
            await migrate.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    public async Task<Session> Create(CancellationToken ct)
    {
        var id = Guid.NewGuid();
        await using var db = new SqlConnection(connectionString);
        await db.OpenAsync(ct);
        using var tx = db.BeginTransaction();
        using var seed = new SqlCommand("""
            INSERT INTO dbo.MD_Sessions (Id, Reference) VALUES (@id,'REC-042');
            INSERT INTO dbo.MD_Events (SessionId,Kind,Code,Note,At)
                VALUES (@id,'opened','','',DATEADD(minute,-10,@now));
            INSERT INTO dbo.MD_Parcels (SessionId,Code,Condition,Note,At)
                SELECT @id, 'MD-' + RIGHT('000'+CAST(n AS varchar(2)),3),
                       CASE WHEN n <= 10 THEN 'ok' ELSE 'pending' END, '',
                       CASE WHEN n <= 10 THEN DATEADD(minute,n-10,@now) ELSE NULL END
                FROM (VALUES (1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12)) seed(n);
            INSERT INTO dbo.MD_Events (SessionId,Kind,Code,Note,At)
                SELECT TOP (10) SessionId,'scan',Code,Note,At
                FROM dbo.MD_Parcels
                WHERE SessionId=@id AND At IS NOT NULL
                ORDER BY Code;
            """, db, tx);
        seed.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        seed.Parameters.Add("@now", SqlDbType.DateTimeOffset).Value = clock.GetUtcNow();
        await seed.ExecuteNonQueryAsync(ct);
        var session = await Snapshot(db, tx, id, true, ct);
        await tx.CommitAsync(ct);
        return session;
    }

    // Every operation first locks the parent. Shared readers see the same transaction
    // boundary for the header, parcels and timeline. Exclusive writers serialize per session.
    private async Task<T> InSession<T>(Guid id, bool write,
        Func<SqlConnection, SqlTransaction, Session, Task<T>> run, CancellationToken ct)
    {
        await using var db = new SqlConnection(connectionString);
        await db.OpenAsync(ct);
        using var tx = db.BeginTransaction();
        var session = await Snapshot(db, tx, id, write, ct);
        var result = await run(db, tx, session);
        await tx.CommitAsync(ct);
        return result;
    }

    public Task<Session> Get(Guid id, CancellationToken ct) =>
        InSession(id, false, (_, _, session) => Task.FromResult(session), ct);

    public Task<ScanResult> Scan(Guid id, ScanRequest request, CancellationToken ct) =>
        InSession(id, true, async (db, tx, session) =>
        {
            var now = clock.GetUtcNow();
            var parcel = ReceptionRules.Scan(session, request, now);
            if (parcel is null) return new ScanResult("duplicate", session);
            using var update = new SqlCommand("""
                UPDATE dbo.MD_Parcels SET Condition=@condition, Note=@note, At=@now
                    WHERE SessionId=@id AND Code=@code;
                INSERT INTO dbo.MD_Events (SessionId,Kind,Code,Note,At)
                    VALUES (@id,'scan',@code,@note,@now);
                """, db, tx);
            update.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
            update.Parameters.Add("@code", SqlDbType.VarChar, 6).Value = parcel.Code;
            update.Parameters.Add("@condition", SqlDbType.VarChar, 7).Value = parcel.Condition;
            update.Parameters.Add("@note", SqlDbType.NVarChar, 160).Value = parcel.Note;
            update.Parameters.Add("@now", SqlDbType.DateTimeOffset).Value = now;
            await update.ExecuteNonQueryAsync(ct);
            return new ScanResult("registered", await Snapshot(db, tx, id, true, ct));
        }, ct);

    public Task<(bool Changed, Session Session)> Close(Guid id, CloseRequest request, CancellationToken ct) =>
        InSession(id, true, async (db, tx, session) =>
        {
            var note = ReceptionRules.Close(session, request);
            if (note is null) return (false, session);
            using var close = new SqlCommand("""
                UPDATE dbo.MD_Sessions SET Closed=1, CloseNote=@note WHERE Id=@id;
                INSERT INTO dbo.MD_Events (SessionId,Kind,Code,Note,At)
                    VALUES (@id,'close','',@note,@now);
                """, db, tx);
            close.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
            close.Parameters.Add("@note", SqlDbType.NVarChar, 160).Value = note;
            close.Parameters.Add("@now", SqlDbType.DateTimeOffset).Value = clock.GetUtcNow();
            await close.ExecuteNonQueryAsync(ct);
            return (true, await Snapshot(db, tx, id, true, ct));
        }, ct);

    private static async Task<Session> Snapshot(SqlConnection db, SqlTransaction tx, Guid id, bool write, CancellationToken ct)
    {
        var parentLock = write ? "XLOCK,ROWLOCK" : "HOLDLOCK,ROWLOCK";
        using var query = new SqlCommand($"""
            SELECT Reference,Closed,CloseNote FROM dbo.MD_Sessions WITH ({parentLock}) WHERE Id=@id;
            SELECT Code,Condition,Note,At FROM dbo.MD_Parcels WHERE SessionId=@id ORDER BY Code;
            SELECT Kind,Code,Note,At FROM dbo.MD_Events WHERE SessionId=@id ORDER BY Id DESC;
            """, db, tx);
        query.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        using var reader = await query.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) throw new RuleException(404, "La sesión no existe.");
        var reference = reader.GetString(0);
        var closed = reader.GetBoolean(1);
        var closeNote = reader.GetString(2);
        await reader.NextResultAsync(ct);
        var parcels = new List<Parcel>();
        while (await reader.ReadAsync(ct))
            parcels.Add(new(reader.GetString(0), reader.GetString(1), reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetDateTimeOffset(3)));
        await reader.NextResultAsync(ct);
        var events = new List<ReceptionEvent>();
        while (await reader.ReadAsync(ct))
            events.Add(new(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetDateTimeOffset(3)));
        return new Session(id, reference, closed, closeNote, parcels, events);
    }
}
