using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Web;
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
        await second.GetByTestId("shift-reason").FillAsync("Segunda decisión revisada");
        await ConfirmWithKeyboard(second, "\"2\"", 200);
        await first.ReloadAsync(new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await Expect(first.GetByTestId("shift-revision")).ToHaveTextAsync("3");
        var timeline = first.GetByTestId("shift-history");
        await Expect(timeline).ToContainTextAsync("Segunda decisión revisada");
        await Expect(timeline).ToContainTextAsync("Plaza disponible en B");
        var committed = await ReadShift(desk.APIRequest, resource);
        var entries = committed["history"]!.AsArray();
        Require(entries.Count == 2 && (int)entries[0]!["revision"]! == 3 && (int)entries[1]!["revision"]! == 2,
            "El historial recargado debe conservar ambas decisiones en orden.");
        await CheckLayout(second);
        await Photo(first, "turno-historial.png");
        Verified("Simular de nuevo, confirmar y recargar conserva el plan y sus dos revisiones");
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
