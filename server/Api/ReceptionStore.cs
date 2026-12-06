using System.Data;
using Microsoft.Data.SqlClient;

namespace MuelleDoce;

public sealed class ReceptionStore(string connectionString, TimeProvider clock)
{
    public Task Initialize(CancellationToken ct = default) =>
        SqlMigration.Apply(connectionString, 1, "001_Recepciones.sql", ct);

    public Task<Session> Create(CancellationToken ct) =>
        SqlTransactionRetry.Run(() => CreateOnce(ct), ct);

    private async Task<Session> CreateOnce(CancellationToken ct)
    {
        var id = Guid.NewGuid();
        await using var db = SqlConnections.Create(connectionString);
        await db.OpenAsync(ct);
        using var tx = db.BeginTransaction();
        using var seed = new SqlCommand("""
            SET NOCOUNT ON;
            DECLARE @parcels TABLE (Code varchar(6) PRIMARY KEY, Condition varchar(7), Note nvarchar(160), At datetimeoffset(7));
            DECLARE @events TABLE (Id bigint PRIMARY KEY, Kind varchar(8), Code varchar(6), Note nvarchar(160), At datetimeoffset(7));
            INSERT INTO dbo.MD_Sessions (Id, Reference)
                OUTPUT inserted.Reference, inserted.Closed, inserted.CloseNote
                VALUES (@id,'REC-042');
            INSERT INTO dbo.MD_Events (SessionId,Kind,Code,Note,At)
                OUTPUT inserted.Id, inserted.Kind, inserted.Code, inserted.Note, inserted.At INTO @events
                VALUES (@id,'opened','','',DATEADD(minute,-10,@now));
            INSERT INTO dbo.MD_Parcels (SessionId,Code,Condition,Note,At)
                OUTPUT inserted.Code, inserted.Condition, inserted.Note, inserted.At INTO @parcels
                SELECT @id, 'MD-' + RIGHT('000'+CAST(n AS varchar(2)),3),
                       CASE WHEN n <= 10 THEN 'ok' ELSE 'pending' END, '',
                       CASE WHEN n <= 10 THEN DATEADD(minute,n-10,@now) ELSE NULL END
                FROM (VALUES (1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12)) seed(n);
            INSERT INTO dbo.MD_Events (SessionId,Kind,Code,Note,At)
                OUTPUT inserted.Id, inserted.Kind, inserted.Code, inserted.Note, inserted.At INTO @events
                SELECT TOP (10) @id,'scan',Code,Note,At FROM @parcels WHERE At IS NOT NULL
                ORDER BY Code;
            SELECT Code,Condition,Note,At FROM @parcels ORDER BY Code;
            SELECT Kind,Code,Note,At FROM @events ORDER BY Id DESC;
            """, db, tx);
        seed.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        seed.Parameters.Add("@now", SqlDbType.DateTimeOffset).Value = clock.GetUtcNow();
        // Build the response from this transaction's actual INSERT outputs. Concurrent
        // initializations can return their own history without touching other sessions' events.
        Session session;
        using (var reader = await seed.ExecuteReaderAsync(ct))
            session = await ReadSession(reader, id, ct);
        await tx.CommitAsync(ct);
        return session;
    }

    // Every operation first locks the parent. Shared readers see the same transaction
    // boundary for the header, parcels and timeline. Exclusive writers serialize per session.
    private Task<T> InSession<T>(Guid id, bool write,
        Func<SqlConnection, SqlTransaction, Session, Task<T>> run, CancellationToken ct) =>
        SqlTransactionRetry.Run(() => InSessionOnce(id, write, run, ct), ct);

    private async Task<T> InSessionOnce<T>(Guid id, bool write,
        Func<SqlConnection, SqlTransaction, Session, Task<T>> run, CancellationToken ct)
    {
        await using var db = SqlConnections.Create(connectionString);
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
            SELECT Reference,Closed,CloseNote
                FROM dbo.MD_Sessions WITH ({parentLock}, FORCESEEK (PK_MD_Sessions (Id))) WHERE Id=@id;
            SELECT Code,Condition,Note,At
                FROM dbo.MD_Parcels WITH (FORCESEEK (PK_MD_Parcels (SessionId))) WHERE SessionId=@id ORDER BY Code;
            SELECT Kind,Code,Note,At
                FROM dbo.MD_Events WITH (FORCESEEK (IX_MD_Events_Session (SessionId)))
                WHERE SessionId=@id ORDER BY Id DESC;
            """, db, tx);
        query.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        using var reader = await query.ExecuteReaderAsync(ct);
        return await ReadSession(reader, id, ct);
    }

    private static async Task<Session> ReadSession(SqlDataReader reader, Guid id, CancellationToken ct)
    {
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
