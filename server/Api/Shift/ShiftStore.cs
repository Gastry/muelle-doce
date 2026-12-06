using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace MuelleDoce.Shifts;

public sealed class ShiftStore(string connectionString, TimeProvider clock)
{
    public Task Initialize(CancellationToken ct) =>
        SqlMigration.Apply(connectionString, 2, "002_Turnos.sql", ct);

    public Task<ShiftState> Get(Guid id, CancellationToken ct) =>
        SqlTransactionRetry.Run(() => GetOnce(id, ct), ct);

    private async Task<ShiftState> GetOnce(Guid id, CancellationToken ct)
    {
        await using var db = SqlConnections.Create(connectionString);
        await db.OpenAsync(ct);
        await using var tx = (SqlTransaction)await db.BeginTransactionAsync(ct);
        var current = await Read(db, tx, id, false, ct);
        await tx.CommitAsync(ct);
        return current;
    }

    public Task<ShiftState> Decide(Guid id, string etag, DecisionRequest input, CancellationToken ct) =>
        SqlTransactionRetry.Run(() => DecideOnce(id, etag, input, ct), ct);

    private async Task<ShiftState> DecideOnce(Guid id, string etag, DecisionRequest input, CancellationToken ct)
    {
        await using var db = SqlConnections.Create(connectionString);
        await db.OpenAsync(ct);
        await using var tx = (SqlTransaction)await db.BeginTransactionAsync(ct);
        var current = await Read(db, tx, id, true, ct);
        if (!string.Equals(etag, Quote(current.Revision), StringComparison.Ordinal))
            throw new RuleException(412, "El turno cambió o el ETag no es válido. Consulta el plan y vuelve a simular.");
        var reason = ShiftPlanner.DecisionReason(input.Reason);
        var plan = ShiftPlanner.Plan(current.Loads, input.Delay, input.Strategy);
        var decision = new ShiftDecision(current.Revision + 1, clock.GetUtcNow(), input.Delay, plan.Strategy,
            reason, plan.WaitMinutes, plan.Moved);
        using var save = new SqlCommand("""
            INSERT INTO dbo.MD_ShiftDecisions
                (SessionId,Revision,At,Delay,Strategy,Reason,WaitMinutes,Moved,Loads)
                VALUES (@id,@revision,@at,@delay,@strategy,@reason,@wait,@moved,@loads);
            """, db, tx);
        save.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        save.Parameters.Add("@revision", SqlDbType.Int).Value = decision.Revision;
        save.Parameters.Add("@at", SqlDbType.DateTimeOffset).Value = decision.At;
        save.Parameters.Add("@delay", SqlDbType.Int).Value = decision.Delay;
        save.Parameters.Add("@strategy", SqlDbType.VarChar, 7).Value = decision.Strategy;
        save.Parameters.Add("@reason", SqlDbType.NVarChar, 160).Value = decision.Reason;
        save.Parameters.Add("@wait", SqlDbType.Int).Value = decision.WaitMinutes;
        save.Parameters.Add("@moved", SqlDbType.Int).Value = decision.Moved;
        save.Parameters.Add("@loads", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(plan.Loads);
        await save.ExecuteNonQueryAsync(ct);
        await tx.CommitAsync(ct);
        return new ShiftState(decision.Revision, plan.Loads, [decision, ..current.History]);
    }

    public static string Quote(int revision) => FormattableString.Invariant($"\"{revision}\"");

    private static async Task<ShiftState> Read(SqlConnection db, SqlTransaction tx, Guid id, bool write, CancellationToken ct)
    {
        // The existing reception row also serializes the first decision of an older session.
        // A preview never creates a row, even when the session predates migration 002.
        string parentLock = write ? "XLOCK,ROWLOCK" : "HOLDLOCK,ROWLOCK";
        using var query = new SqlCommand($"""
            SELECT Id FROM dbo.MD_Sessions WITH ({parentLock}, FORCESEEK (PK_MD_Sessions (Id))) WHERE Id=@id;
            SELECT TOP (1) Loads
                FROM dbo.MD_ShiftDecisions WITH (FORCESEEK (PK_MD_ShiftDecisions (SessionId)))
                WHERE SessionId=@id ORDER BY Revision DESC;
            SELECT Revision,At,Delay,Strategy,Reason,WaitMinutes,Moved
                FROM dbo.MD_ShiftDecisions WITH (FORCESEEK (PK_MD_ShiftDecisions (SessionId)))
                WHERE SessionId=@id ORDER BY Revision DESC;
            """, db, tx);
        query.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        using var reader = await query.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) throw new RuleException(404, "La sesión de recepción no existe.");
        await reader.NextResultAsync(ct);
        if (!await reader.ReadAsync(ct)) return ShiftPlanner.Initial();
        var loads = JsonSerializer.Deserialize<DockLoad[]>(reader.GetString(0))
            ?? throw new InvalidDataException("La revisión persistida carece de cargas.");
        await reader.NextResultAsync(ct);
        var history = new List<ShiftDecision>();
        while (await reader.ReadAsync(ct))
            history.Add(new(reader.GetInt32(0), reader.GetDateTimeOffset(1), reader.GetInt32(2),
                reader.GetString(3), reader.GetString(4), reader.GetInt32(5), reader.GetInt32(6)));
        return new ShiftState(history[0].Revision, loads, history);
    }
}
