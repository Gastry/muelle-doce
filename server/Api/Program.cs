using Microsoft.AspNetCore.SignalR;
using MuelleDoce;

var app = ReceptionApi.Build(args);
await app.Services.GetRequiredService<ReceptionStore>().Initialize();
await app.RunAsync();

namespace MuelleDoce
{
    public sealed class ReceptionHub : Hub
    {
        public Task Join(Guid id) => Groups.AddToGroupAsync(Context.ConnectionId, id.ToString("N"));
    }

    public static class ReceptionApi
    {
        public static WebApplication Build(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            var connectionString = builder.Configuration.GetConnectionString("Recepciones")
                ?? throw new InvalidOperationException("Configura ConnectionStrings__Recepciones para SQL Server.");
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddSingleton(services =>
                new ReceptionStore(connectionString, services.GetRequiredService<TimeProvider>()));
            builder.Services.AddOpenApi();
            builder.Services.AddSignalR();
            var app = builder.Build();
            app.Use(async (http, next) =>
            {
                try { await next(); }
                catch (RuleException error)
                {
                    http.Response.StatusCode = error.Status;
                    await http.Response.WriteAsJsonAsync(new ApiError(error.Message));
                }
                catch (BadHttpRequestException error)
                {
                    http.Response.StatusCode = error.StatusCode;
                    await http.Response.WriteAsJsonAsync(new ApiError("Revisa el formato de la petición."));
                }
            });
            app.UseStatusCodePages(async context =>
            {
                var response = context.HttpContext.Response;
                await response.WriteAsJsonAsync(new ApiError(response.StatusCode == 404
                    ? "El recurso solicitado no existe." : "Revisa el formato de la petición."));
            });
            var servesWeb = File.Exists(Path.Combine(app.Environment.ContentRootPath, "wwwroot", "index.html"));
            if (servesWeb)
            {
                app.UseDefaultFiles();
                app.UseStaticFiles();
            }
            // Resolve directory indexes (including /presentacion/) before selecting the SPA fallback.
            app.UseRouting();
            app.MapOpenApi();
            app.MapGet("/health", () => Results.Ok(new { status = "ready" }));
            app.MapGet("/api/capabilities", () => new { signalR = true, storage = "SQL Server" });
            app.MapHub<ReceptionHub>("/hubs/recepciones");
            var sessions = app.MapGroup("/api/sessions").WithTags("Recepciones");
            sessions.MapPost("/", async (ReceptionStore store, CancellationToken ct) =>
            {
                var result = await store.Create(ct);
                return Results.Created($"/api/sessions/{result.Id}", result);
            }).WithName("AbrirRecepcion").Produces<Session>(201);
            sessions.MapGet("/{id:guid}", async (Guid id, ReceptionStore store, CancellationToken ct) =>
                await store.Get(id, ct)).WithName("ConsultarRecepcion").Produces<Session>().Produces<ApiError>(404);
            sessions.MapPost("/{id:guid}/scans", async (Guid id, ScanRequest request, ReceptionStore store,
                IHubContext<ReceptionHub> hub, CancellationToken ct) =>
            {
                var scan = await store.Scan(id, request, ct);
                if (scan.Outcome == "registered")
                    await hub.Clients.Group(id.ToString("N")).SendAsync("changed", CancellationToken.None);
                return scan;
            }).WithName("RegistrarBulto").Produces<ScanResult>().Produces<ApiError>(400)
                .Produces<ApiError>(404).Produces<ApiError>(409);
            sessions.MapPost("/{id:guid}/close", async (Guid id, CloseRequest request, ReceptionStore store,
                IHubContext<ReceptionHub> hub, CancellationToken ct) =>
            {
                var (changed, session) = await store.Close(id, request, ct);
                if (changed) await hub.Clients.Group(id.ToString("N")).SendAsync("changed", CancellationToken.None);
                return session;
            }).WithName("CerrarRecepcion").Produces<Session>().Produces<ApiError>(400)
                .Produces<ApiError>(404).Produces<ApiError>(409);
            if (servesWeb)
            {
                app.MapFallback(async http =>
                {
                    var path = http.Request.Path;
                    if (path.StartsWithSegments("/api") || path.StartsWithSegments("/hubs") ||
                        path.StartsWithSegments("/openapi") || !HttpMethods.IsGet(http.Request.Method))
                    {
                        http.Response.StatusCode = StatusCodes.Status404NotFound;
                        return;
                    }
                    http.Response.ContentType = "text/html; charset=utf-8";
                    await http.Response.SendFileAsync(Path.Combine(app.Environment.WebRootPath, "index.html"));
                });
            }
            return app;
        }
    }
}
