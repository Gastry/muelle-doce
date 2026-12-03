using System.Text.Json.Nodes;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace MuelleDoce.Acceptance;

internal sealed partial class BrowserJourney
{
    private async Task ShiftJourney(IBrowser browser)
    {
        await using var desk = await browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 1440, Height = 900 },
            ReducedMotion = ReducedMotion.Reduce
        });
        var first = await Page(desk, options.Site);
        await first.GetByTestId("shift-open").ClickAsync();
        await Expect(first.GetByTestId("shift-revision")).ToHaveTextAsync("1");
        var link = new Uri(first.Url);
        string? key = HttpUtility.ParseQueryString(link.Query)["session"];
        Require(Guid.TryParse(key, out _), "El centro de operaciones debe conservar el enlace de sesión.");
        await using var tablet = await browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 820, Height = 1180 }, IsMobile = true, HasTouch = true,
            ReducedMotion = ReducedMotion.Reduce
        });
        var second = await Page(tablet, link);
        await Expect(second.GetByTestId("shift-revision")).ToHaveTextAsync("1");
        await CheckLayout(second);

        var resource = new Uri(options.Site, $"/api/sessions/{key}/shift");
        var initial = await ReadShift(desk.APIRequest, resource);
        await Task.WhenAll(Simulate(first), Simulate(second));
        foreach (var page in new[] { first, second })
        {
            await Expect(page.GetByTestId("shift-keep-wait")).ToContainTextAsync(new Regex(@"\b60\b"));
            await Expect(page.GetByTestId("shift-balance-wait")).ToContainTextAsync(new Regex(@"\b0\b"));
        }
        Require(JsonNode.DeepEquals(initial, await ReadShift(desk.APIRequest, resource)),
            "Ver las alternativas en ambos navegadores modificó el plan vigente.");
        Verified("Dos navegadores comparan 60 y 0 minutos de espera sin modificar el turno");
        await Photo(first, "turno-comparacion.png");

        await first.GetByTestId("shift-balance").ClickAsync();
        await first.GetByTestId("shift-reason").FillAsync("Plaza disponible en B");
        await second.GetByTestId("shift-keep").ClickAsync();
        await second.GetByTestId("shift-reason").FillAsync("Mantener carga en A");
        await ConfirmWithKeyboard(first, "\"1\"", 200);
        await Expect(first.GetByTestId("shift-revision")).ToHaveTextAsync("2");
        var winner = await ReadShift(desk.APIRequest, resource);
        Require((int)winner["revision"]! == 2 && winner["history"]!.AsArray().Count == 1
            && (string?)winner["history"]![0]!["strategy"] == "balance", "La decisión ganadora no quedó guardada.");
        Verified("Confirmar con el teclado guarda la redistribución y una única decisión");

        await ConfirmWithKeyboard(second, "\"1\"", 412);
        await Expect(second.GetByTestId("shift-feedback")).ToBeVisibleAsync();
        Require(JsonNode.DeepEquals(winner, await ReadShift(desk.APIRequest, resource)),
            "El navegador que conservaba el borrador antiguo modificó el turno.");
        await Photo(second, "turno-conflicto-tablet.png");
        Verified("La tablet recibe 412 y conserva el plan elegido por la otra persona");

        await Simulate(second);
        await second.GetByTestId("shift-keep").ClickAsync();
        const string secondReason = "+30 minutos; revisión \"segunda\"";
        await second.GetByTestId("shift-reason").FillAsync(secondReason);
        await ConfirmWithKeyboard(second, "\"2\"", 200);
        await first.ReloadAsync(new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await Expect(first.GetByTestId("shift-revision")).ToHaveTextAsync("3");
        var timeline = first.GetByTestId("shift-history");
        await Expect(timeline).ToContainTextAsync(secondReason);
        await Expect(timeline).ToContainTextAsync("Plaza disponible en B");
        var committed = await ReadShift(desk.APIRequest, resource);
        var entries = committed["history"]!.AsArray();
        Require(entries.Count == 2 && (int)entries[0]!["revision"]! == 3 && (int)entries[1]!["revision"]! == 2
            && (string?)entries[0]!["reason"] == secondReason,
            "El historial recargado debe conservar ambas decisiones en orden.");
        await CheckLayout(second);
        await Photo(first, "turno-historial.png");
        Verified("Simular de nuevo, confirmar y recargar conserva el plan y sus dos revisiones");
        await ExportShift(first, entries);
    }

    private async Task ExportShift(IPage page, JsonArray entries)
    {
        var export = await page.RunAndWaitForDownloadAsync(() => page.GetByTestId("shift-export").ClickAsync());
        Require(export.SuggestedFilename == "muelle-doce-decisiones-r3.csv",
            $"Nombre de descarga inesperado: {export.SuggestedFilename}");
        using var source = await export.CreateReadStreamAsync();
        using var buffer = new MemoryStream();
        await source.CopyToAsync(buffer);
        var bytes = buffer.ToArray();
        Require(bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble), "El CSV no lleva BOM UTF-8.");
        var text = new UTF8Encoding(false, true).GetString(bytes, Encoding.UTF8.Preamble.Length,
            bytes.Length - Encoding.UTF8.Preamble.Length);
        using var csv = new TextFieldParser(new StringReader(text)) { HasFieldsEnclosedInQuotes = true };
        csv.SetDelimiters(";");
        string[] columns = ["Revisión", "Fecha UTC", "Decisión", "Retraso (min)", "Espera (min)", "Cambios de muelle", "Motivo"];
        Require(csv.ReadFields()!.SequenceEqual(columns), "Cabecera inesperada en el CSV.");
        for (int i = 0; i < entries.Count; i++)
        {
            var decision = entries[i]!;
            var row = csv.ReadFields();
            Require(row is { Length: 7 }, "El separador del motivo ha descompuesto una fila.");
            var reason = decision["reason"]!.GetValue<string>();
            string[] expected = [
                decision["revision"]!.ToString(), decision["at"]!.GetValue<string>(),
                (string?)decision["strategy"] == "keep" ? "Mantener muelles" : "Equilibrar carga",
                decision["delay"]!.ToString(), decision["waitMinutes"]!.ToString(), decision["moved"]!.ToString(),
                i == 0 ? "'" + reason : reason
            ];
            Require(row!.SequenceEqual(expected), "El CSV difiere del historial o interpreta el motivo como fórmula.");
        }
        Require(csv.EndOfData, "El CSV contiene decisiones adicionales.");
        Verified("La descarga CSV conserva nombre, fechas, comillas y separadores y trata el motivo como texto");
    }

    private static async Task Simulate(IPage page)
    {
        await page.GetByTestId("shift-delay").SelectOptionAsync("30");
        var response = await page.RunAndWaitForResponseAsync(
            () => page.GetByTestId("shift-preview").ClickAsync(),
            r => r.Url.EndsWith("/shift/preview", StringComparison.Ordinal) && r.Request.Method == "POST");
        Require(response.Status == 200, $"La simulación devolvió HTTP {response.Status}.");
        await Expect(page.GetByTestId("shift-keep")).ToBeVisibleAsync();
    }

    private static async Task ConfirmWithKeyboard(IPage page, string tag, int status)
    {
        var confirm = page.GetByTestId("shift-confirm");
        await confirm.FocusAsync();
        var response = await page.RunAndWaitForResponseAsync(
            () => page.Keyboard.PressAsync("Enter"),
            r => r.Url.EndsWith("/shift/decisions", StringComparison.Ordinal) && r.Request.Method == "POST");
        Require(response.Status == status, $"Confirmación del turno: HTTP {response.Status}; se esperaba {status}.");
        Require(await response.Request.HeaderValueAsync("if-match") == tag,
            $"La confirmación debe conservar la revisión simulada {tag}.");
    }

    private static async Task<JsonNode> ReadShift(IAPIRequestContext api, Uri resource)
    {
        var response = await api.GetAsync(resource.AbsoluteUri);
        Require(response.Ok, $"GET del turno: HTTP {response.Status}.");
        return JsonNode.Parse(await response.TextAsync())!;
    }
}
