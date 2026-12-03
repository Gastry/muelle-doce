using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.OpenApi;

namespace MuelleDoce.Shifts;

public static class ShiftEndpoints
{
    public static void MapShift(this RouteGroupBuilder sessions)
    {
        var shift = sessions.MapGroup("/{id:guid}/shift").WithTags("Planificación del turno");
        shift.MapGet("/", async (Guid id, ShiftStore store, HttpResponse response, CancellationToken ct) =>
        {
            var state = await store.Get(id, ct);
            response.Headers.ETag = ShiftStore.Quote(state.Revision);
            return state;
        }).WithName("ConsultarTurno").Produces<ShiftState>().ProducesProblem(404)
            .AddOpenApiOperationTransformer(DescribeRevision);

        shift.MapPost("/preview", async (Guid id, PreviewRequest request, ShiftStore store,
            HttpResponse response, CancellationToken ct) =>
        {
            var state = await store.Get(id, ct);
            var alternatives = ShiftPlanner.Preview(state, request.Delay);
            response.Headers.ETag = ShiftStore.Quote(state.Revision);
            return alternatives;
        }).WithName("SimularRetraso").Produces<Alternatives>().ProducesProblem(400)
            .ProducesProblem(404).ProducesProblem(409).AddOpenApiOperationTransformer(DescribeRevision);

        shift.MapPost("/decisions", async (Guid id, DecisionRequest request, ShiftStore store,
            [FromHeader(Name = "If-Match")] string? ifMatch, HttpContext http,
            IHubContext<ReceptionHub> hub, ILogger<ShiftStore> logger, CancellationToken ct) =>
        {
            if (!http.Request.Headers.ContainsKey("If-Match"))
                throw new RuleException(428, "Envía el ETag del turno en If-Match para confirmar.");
            var state = await store.Decide(id, ifMatch ?? "", request, ct);
            var decision = state.History[0];
            logger.LogInformation("Turno confirmado en revisión {Revision} con {Strategy}; espera {WaitMinutes} y cambios de muelle {Moved}",
                state.Revision, decision.Strategy, decision.WaitMinutes, decision.Moved);
            http.Response.Headers.ETag = ShiftStore.Quote(state.Revision);
            // The transaction has committed. A disconnected caller cannot cancel the group notification.
            await hub.Clients.Group(id.ToString("N")).SendAsync("changed", CancellationToken.None);
            return state;
        }).WithName("ConfirmarDecision").Produces<ShiftState>().ProducesProblem(400)
            .ProducesProblem(404).ProducesProblem(409).ProducesProblem(412).ProducesProblem(428)
            .AddOpenApiOperationTransformer(DescribeRevision);
    }

    private static Task DescribeRevision(OpenApiOperation operation,
        Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext context, CancellationToken ct)
    {
        if (operation.Responses?["200"] is OpenApiResponse success)
        {
            success.Headers ??= new Dictionary<string, IOpenApiHeader>();
            success.Headers["ETag"] = new OpenApiHeader
            {
                Description = "Revisión fuerte del plan, entre comillas.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String }
            };
        }
        if (operation.Parameters?.FirstOrDefault(p => p.Name == "If-Match") is OpenApiParameter precondition)
        {
            precondition.Required = true;
            precondition.Description = "Un único ETag fuerte obtenido al consultar o simular el turno.";
        }
        return Task.CompletedTask;
    }

    public static bool IsShiftPath(PathString path)
    {
        if (!path.StartsWithSegments("/api/sessions", out var rest)) return false;
        var parts = rest.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts is { Length: >= 2 } && parts[1].Equals("shift", StringComparison.OrdinalIgnoreCase);
    }

    public static Task WriteProblem(HttpContext http, int status, string detail)
    {
        var title = status switch
        {
            400 => "Petición inválida",
            404 => "Recurso desconocido",
            409 => "Conflicto de planificación",
            412 => "La precondición no se cumple",
            428 => "Se requiere una precondición",
            _ => "Error al procesar el turno"
        };
        return Results.Problem(statusCode: status, title: title, detail: detail,
            extensions: new Dictionary<string, object?> { ["traceId"] = TraceId(http) }).ExecuteAsync(http);
    }

    public static string TraceId(HttpContext http) => Activity.Current?.Id ?? http.TraceIdentifier;
}
