namespace MuelleDoce;

public sealed record ScanRequest(string? Code, string? Condition, string? Note = null);
public sealed record CloseRequest(string? Note = null);
public sealed record Parcel(string Code, string Condition, string Note, DateTimeOffset? At);
public sealed record ReceptionEvent(string Kind, string Code, string Note, DateTimeOffset At);
public sealed record Session(Guid Id, string Reference, bool Closed, string CloseNote,
    IReadOnlyList<Parcel> Parcels, IReadOnlyList<ReceptionEvent> Events)
{
    public int Expected => Parcels.Count;
    public int Received => Parcels.Count(p => p.At.HasValue);
    public int Damaged => Parcels.Count(p => p.Condition == "damaged");
}

public sealed record ScanResult(string Outcome, Session Session);
public sealed record ApiError(string Message);
public sealed class RuleException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

public static class ReceptionRules
{
    public static Parcel? Scan(Session session, ScanRequest request, DateTimeOffset now)
    {
        var parcel = session.Parcels.FirstOrDefault(p => p.Code == request.Code)
            ?? throw new RuleException(400, "Esta etiqueta no pertenece a la recepción.");
        if (request.Condition is not ("ok" or "damaged"))
            throw new RuleException(400, "Indica si el bulto está correcto o dañado.");
        var note = NormalizeNote(request.Note);
        if (request.Condition == "damaged" && note.Length == 0)
            throw new RuleException(400, "Describe la incidencia del bulto dañado.");

        if (parcel.At.HasValue)
        {
            if (parcel.Condition == request.Condition && parcel.Note == note) return null;
            throw new RuleException(409, "El bulto ya se registró con otros datos.");
        }
        if (session.Closed)
            throw new RuleException(409, "La recepción está cerrada.");
        return new Parcel(parcel.Code, request.Condition, note, now);
    }

    public static string? Close(Session session, CloseRequest request)
    {
        var note = NormalizeNote(request.Note);
        if (session.Closed) return null;
        if (session.Received < session.Expected && note.Length == 0)
            throw new RuleException(409, "Faltan bultos. Indica un motivo para cerrar.");
        return note;
    }

    private static string NormalizeNote(string? value)
    {
        var note = value?.Trim() ?? "";
        if (note.Length > 160)
            throw new RuleException(400, "La nota admite un máximo de 160 caracteres.");
        return note;
    }
}
