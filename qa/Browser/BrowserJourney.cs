using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Web;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace MuelleDoce.Acceptance;

internal sealed partial class BrowserJourney(JourneyOptions options)
{
    private readonly List<string> checks = [];
    private readonly ConcurrentQueue<string> errors = new();
    private static readonly PageGotoOptions Navigation = new() { WaitUntil = WaitUntilState.DOMContentLoaded };

    public static async Task<int> Main(string[] args)
    {
        if (args is ["--help"] or ["-h"])
        {
            Console.WriteLine(JourneyOptions.Usage);
            return 0;
        }
        try
        {
            var test = new BrowserJourney(JourneyOptions.Parse(args));
            try
            {
                await test.Run();
                await test.Report(null);
                return 0;
            }
            catch (Exception failure)
            {
                await test.Report(failure.Message);
                throw;
            }
        }
        catch (Exception failure)
        {
            Console.Error.WriteLine(failure.Message);
            return 1;
        }
    }

    private async Task Run()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();
        await using var desktop = await browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 1440, Height = 900 },
            DeviceScaleFactor = 2,
            ReducedMotion = ReducedMotion.Reduce
        });
        var supervisor = await ReadGuide(desktop);
        await supervisor.GetByRole(AriaRole.Link, new() { Name = "Abrir Supervisión", Exact = true }).ClickAsync();
        var count = supervisor.GetByTestId("received-count");
        await Expect(count).ToHaveTextAsync("10", new() { Timeout = 45_000 });
        await SwitchWorkstations(supervisor);
        Verified("Sesión nueva con diez bultos, compartida al recorrer los tres puestos con teclado");
        await Photo(supervisor, "supervision.png");
        await Manifest(supervisor);

        string camera = Path.Combine(Path.GetTempPath(), $"muelle-{Guid.NewGuid():N}.y4m");
        try
        {
            var (mobileUrl, key) = await Pair(supervisor);
            await supervisor.GetByRole(AriaRole.Button, new() { Name = "QR de los bultos" }).ClickAsync();
            var gallery = supervisor.GetByRole(AriaRole.Dialog, new() { Name = "QR de los bultos" });
            var cards = gallery.GetByRole(AriaRole.Article);
            await Expect(cards).ToHaveCountAsync(12);
            await Expect(cards.Nth(0)).ToContainTextAsync("MD-011");
            await Expect(cards.Nth(1)).ToContainTextAsync("MD-012");
            var printed = QrCamera.ReadScreenshot(await CaptureQr(cards.First.GetByRole(AriaRole.Img)));
            Require(QrCamera.Decode(printed) == "MD-011", "La primera etiqueta del plano debe abrir MD-011.");
            QrCamera.WriteVideo(camera, printed);
            await using var handset = await playwright.Chromium.LaunchAsync(new()
            {
                Args = ["--use-fake-device-for-media-stream", "--use-fake-ui-for-media-stream",
                    $"--use-file-for-fake-video-capture={camera}"]
            });
            await using var mobile = await handset.NewContextAsync(new()
            {
                ViewportSize = new() { Width = 390, Height = 844 }, IsMobile = true, HasTouch = true,
                Permissions = ["camera"], ReducedMotion = ReducedMotion.Reduce
            });
            var terminal = await Page(mobile, mobileUrl);
            await Expect(terminal.GetByTestId("manual-code")).ToHaveValueAsync("MD-011", new() { Timeout = 25_000 });
            await Expect(count).ToHaveTextAsync("10");
            // Opening an ordinary terminal still leaves camera activation to the operator.
            await terminal.ReloadAsync();
            await Scan(terminal, count, desktop.APIRequest, key);
            await Expect(cards.Nth(0)).ToContainTextAsync("Recibido");
            await Expect(cards.Nth(1)).ToContainTextAsync("Dañado");
            await Expect(cards.Nth(1)).ToContainTextAsync("MD-012");
            await supervisor.Keyboard.PressAsync("Escape");
            await Close(supervisor, desktop.APIRequest, key);
        }
        finally { File.Delete(camera); }

        await ShiftJourney(browser);
        if (options.Presentation) await Presentation(supervisor);
        if (options.WebKit) await Tablet(playwright);
        Require(errors.IsEmpty, string.Join(Environment.NewLine, errors));
    }

    private async Task<IPage> ReadGuide(IBrowserContext desktop)
    {
        var probeStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseProbe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await desktop.RouteAsync("**/api/capabilities", async route =>
        {
            probeStarted.SetResult();
            await releaseProbe.Task.WaitAsync(TimeSpan.FromSeconds(30));
            await route.FulfillAsync(new() { Status = 503 });
        }, new() { Times = 1 });
        var page = await Page(desktop, options.Site);
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToContainTextAsync("dos veces");
        var run = page.GetByTestId("guide-run");
        var result = page.GetByTestId("guide-result");
        var openings = 0;
        await page.RouteAsync("**/api/sessions", async route =>
        {
            Interlocked.Increment(ref openings);
            await route.FulfillAsync(new() {
                Status = 503, ContentType = "application/json", Body = "{\"message\":\"Servicio temporalmente ocupado\"}"
            });
        });
        try
        {
            await probeStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await run.ClickAsync();
            await Expect(result).ToContainTextAsync("Conectando con el almacén");
            Require(openings == 0, "La portada debe esperar al servicio antes de crear la recepción.");
        }
        finally { releaseProbe.TrySetResult(); }
        await Expect(result).ToContainTextAsync("Servicio temporalmente ocupado", new() { Timeout = 15_000 });
        Require(openings == 1, "Un fallo de la apertura no debe repetir el POST.");
        await page.UnrouteAsync("**/api/sessions");
        await run.ClickAsync();
        await Expect(result).ToContainTextAsync("Una sola entrada", new() { Timeout = 45_000 });
        var receipt = page.GetByRole(AriaRole.Link, new() { Name = "Abrir esta recepción" });
        var url = new Uri(options.Site, (await receipt.GetAttributeAsync("href"))!);
        var id = Guid.Parse(HttpUtility.ParseQueryString(url.Query)["session"]!);
        var saved = await Snapshot(page.Context.APIRequest, id);
        Require((int)saved["received"]! == 11 && saved["events"]!.AsArray()
            .Count(e => (string?)e!["code"] == "MD-011" && (string?)e["kind"] == "scan") == 1,
            "La guía debe mostrar una recepción con un único movimiento para MD-011.");
        await page.GetByRole(AriaRole.Button, new() { Name = "Enlazar terminal móvil" }).ClickAsync();
        var link = new Uri(await page.Locator("#session-link").InputValueAsync());
        var linked = HttpUtility.ParseQueryString(link.Query);
        Require(linked["session"] == id.ToString() && linked["scan"] == "1", "La etiqueta de la guía debe enlazar su recepción.");
        await page.GetByRole(AriaRole.Button, new() { Name = "Volver a la etiqueta MD-011" }).ClickAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Tecnologías y código" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Qué hace cada tecnología" })).ToBeInViewportAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Cómo usé la IA durante el desarrollo" })).ToBeVisibleAsync();
        return page;
    }

    private static async Task SwitchWorkstations(IPage page)
    {
        var banner = page.GetByRole(AriaRole.Banner);
        await Expect(banner.GetByText("Una demo de Juan Mauricio Piano Monzó para Improving Logistics & Consulting", new() { Exact = true })).ToBeInViewportAsync();
        var navigation = page.GetByRole(AriaRole.Navigation, new() { Name = "Cambiar de puesto" });
        await Expect(navigation).ToBeInViewportAsync();
        await Expect(navigation.GetByRole(AriaRole.Button)).ToHaveCountAsync(3);
        var session = HttpUtility.ParseQueryString(new Uri(page.Url).Query)["session"];
        Require(Guid.TryParse(session, out _), "El selector debe abrirse con una sesión válida.");
        await page.GetByRole(AriaRole.Link, new() { Name = "Muelle Doce, inicio" }).FocusAsync();
        var views = new[] {
            ("Turno", "Centro de operaciones"), ("Supervisión", "Recepción de mercancías"), ("Terminal", "Terminal de lectura")
        };
        foreach (var (name, heading) in views)
        {
            await page.Keyboard.PressAsync("Tab");
            var button = navigation.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
            await Expect(button).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            await Expect(navigation.Locator("[aria-current='page']")).ToHaveTextAsync(name);
            await Expect(page.GetByRole(AriaRole.Heading, new() { Name = heading, Level = 1 })).ToBeVisibleAsync();
            Require(HttpUtility.ParseQueryString(new Uri(page.Url).Query)["session"] == session, "Cambiar de puesto cambió la sesión.");
        }
        await page.Keyboard.PressAsync("Shift+Tab");
        await page.Keyboard.PressAsync("Enter");
        await Expect(navigation.Locator("[aria-current='page']")).ToHaveTextAsync("Supervisión");
    }

    private async Task Manifest(IPage page)
    {
        var search = page.GetByRole(AriaRole.Searchbox, new() { Name = "Buscar por código de bulto" });
        var filter = page.GetByRole(AriaRole.Combobox, new() { Name = "Estado", Exact = true });
        await filter.SelectOptionAsync("ok");
        await search.FillAsync("MD-001");
        await Expect(page.Locator("tbody tr")).ToHaveCountAsync(1);
        await page.GetByRole(AriaRole.Button, new() { Name = "Detalle de MD-001" }).ClickAsync();
        var dialog = page.GetByRole(AriaRole.Dialog);
        await Expect(dialog).ToContainTextAsync("MD-001");
        await page.Keyboard.PressAsync("Escape");
        await Expect(dialog).ToHaveCountAsync(0);
        await search.FillAsync("");
        await filter.SelectOptionAsync("pending");
        await Expect(page.Locator("tbody tr")).ToHaveCountAsync(2);
        await page.GetByRole(AriaRole.Button, new() { Name = "Ver QR de MD-012" }).ClickAsync();
        Require(QrCamera.Decode(QrCamera.ReadScreenshot(await CaptureQr(page.GetByTestId("label-qr")))) == "MD-012",
            "Ver QR debe mostrar el bulto de la fila elegida.");
        await page.Keyboard.PressAsync("Escape");
        Verified("Filtro por estado, búsqueda y detalle del manifiesto");
    }

    private async Task<(Uri, Guid)> Pair(IPage page)
    {
        var samples = page.GetByRole(AriaRole.Button, new() { Name = "QR de prueba", Exact = true });
        await samples.ClickAsync();
        var label = page.GetByTestId("label-qr");
        var pixels = QrCamera.ReadScreenshot(await CaptureQr(label));
        Require(QrCamera.Decode(pixels) == "MD-011", "La etiqueta visible no identifica MD-011.");
        await page.GetByRole(AriaRole.Button, new() { Name = "Probar un duplicado MD-001" }).ClickAsync();
        await Expect(label).ToHaveAttributeAsync("alt", "Etiqueta QR de MD-001");
        Require(QrCamera.Decode(QrCamera.ReadScreenshot(await CaptureQr(label))) == "MD-001",
            "La etiqueta de duplicado no identifica el bulto ya recibido.");
        await page.GetByLabel("Bulto del manifiesto").SelectOptionAsync("MD-012");
        await Expect(label).ToHaveAttributeAsync("alt", "Etiqueta QR de MD-012");
        Require(QrCamera.Decode(QrCamera.ReadScreenshot(await CaptureQr(label))) == "MD-012",
            "El QR no coincide con el bulto elegido en el manifiesto.");
        var pairFromLabel = page.GetByRole(AriaRole.Button, new() { Name = "Enlazar terminal móvil" });
        await pairFromLabel.ClickAsync();
        var fromLabel = QrCamera.Decode(QrCamera.ReadScreenshot(await CaptureQr(page.GetByTestId("pair-qr"))));
        await page.Keyboard.PressAsync("Escape");
        await Expect(pairFromLabel).ToBeFocusedAsync();
        Require(QrCamera.Decode(QrCamera.ReadScreenshot(await CaptureQr(label))) == "MD-012",
            "Al cerrar el enlace debe recuperarse la etiqueta elegida.");
        Verified("Los QR de prueba representan el alta, el duplicado y la etiqueta elegida");
        await page.Keyboard.PressAsync("Escape");

        await page.GetByTestId("pair-open").First.ClickAsync();
        var qr = page.GetByTestId("pair-qr");
        var url = new Uri(QrCamera.Decode(QrCamera.ReadScreenshot(await CaptureQr(qr))));
        Require(url.GetLeftPart(UriPartial.Authority) == options.Site.GetLeftPart(UriPartial.Authority),
            "El QR de emparejamiento debe usar el origen de la demo.");
        var query = HttpUtility.ParseQueryString(url.Query);
        Require(url.AbsoluteUri == fromLabel && query["view"] == "operario" && query["scan"] == "1",
            "Ambos accesos deben enlazar la cámara del mismo terminal.");
        Require(Guid.TryParse(query["session"], out var key), "Falta una sesión válida en el QR.");
        await page.GetByRole(AriaRole.Button, new() { Name = "Mostrar QR de prueba" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Dialog, new() { Name = "QR de prueba" })).ToBeVisibleAsync();
        await Expect(label).ToHaveAttributeAsync("alt", "Etiqueta QR de MD-011");
        Verified("El emparejamiento abre la misma sesión y da paso a las etiquetas");
        await page.Keyboard.PressAsync("Escape");
        return (url, key);
    }

    private static async Task<byte[]> CaptureQr(ILocator image)
    {
        await Expect(image).ToBeVisibleAsync();
        await image.EvaluateAsync("img => img.decode()");
        return await image.ScreenshotAsync(new() { Animations = ScreenshotAnimations.Disabled });
    }

    private async Task Scan(IPage page, ILocator count, IAPIRequestContext api, Guid key)
    {
        await page.EvaluateAsync("""
            () => {
                window.scanCues = { tones: [], pulses: [] };
                const start = OscillatorNode.prototype.start;
                OscillatorNode.prototype.start = function (...args) {
                    window.scanCues.tones.push(this.frequency.value);
                    return start.apply(this, args);
                };
                const vibrate = navigator.vibrate?.bind(navigator);
                Object.defineProperty(navigator, 'vibrate', {value: pattern => {
                    window.scanCues.pulses.push([].concat(pattern));
                    return vibrate?.(pattern) ?? false;
                }});
            }
            """);
        var code = page.GetByTestId("manual-code");
        var submit = page.GetByTestId("submit-scan");
        var feedback = page.GetByTestId("scan-feedback");
        await Expect(code).ToBeVisibleAsync();
        await Expect(code).ToHaveValueAsync("");
        await CheckLayout(page);
        await Photo(page, "terminal-movil.png");

        await page.GetByRole(AriaRole.Button, new() { Name = "Probar con una etiqueta de ejemplo" }).ClickAsync();
        await CheckLayout(page);
        await page.GetByRole(AriaRole.Button, new() { Name = "Usar MD-011 en el terminal" }).ClickAsync();
        await Expect(code).ToHaveValueAsync("MD-011");
        await Expect(code).ToBeFocusedAsync();
        await Expect(count).ToHaveTextAsync("10");
        await CheckScanCues(page, "[]", "[]");
        await code.FillAsync("");
        await page.GetByTestId("camera-start").ClickAsync();
        await Expect(code).ToHaveValueAsync("MD-011", new() { Timeout = 20_000 });
        await Expect(feedback).ToContainTextAsync("confirma el registro");
        await Expect(count).ToHaveTextAsync("10");
        await CheckScanCues(page, "[1050]", "[[30]]");
        Verified("El lector web reconoce MD-011 desde getUserMedia en Chromium");
        await submit.ClickAsync();
        await Expect(count).ToHaveTextAsync("11", new() { Timeout = 15_000 });
        await Expect(feedback).ToBeVisibleAsync();
        await CheckScanCues(page, "[1050,780]", "[[30],[85]]");
        Verified("El escaneo de un segundo navegador se refleja en supervisión");

        var before = await Snapshot(api, key);
        await submit.ClickAsync();
        await Expect(feedback).ToContainTextAsync(new Regex("ya|duplicad|repetid", RegexOptions.IgnoreCase));
        await CheckScanCues(page, "[1050,780,440,440]", "[[30],[85],[45,50,45]]");
        Require(JsonNode.DeepEquals(before, await Snapshot(api, key)), "El duplicado ha cambiado el historial.");
        Verified("Duplicado reconocido con inventario e historial intactos");

        await code.FillAsync("MD-012");
        await page.GetByTestId("condition-damaged").ClickAsync();
        await submit.ClickAsync();
        await Expect(page.GetByRole(AriaRole.Alert)).ToContainTextAsync(new Regex("daño", RegexOptions.IgnoreCase));
        await CheckScanCues(page, "[1050,780,440,440]", "[[30],[85],[45,50,45]]");
        await code.FillAsync("MD-999");
        await page.GetByTestId("damage-note").FillAsync("Etiqueta ajena");
        var rejected = await page.RunAndWaitForResponseAsync(() => submit.ClickAsync(),
            reply => reply.Request.Method == "POST" && reply.Url.EndsWith("/scans", StringComparison.Ordinal));
        Require(rejected.Status == 400, "La etiqueta ajena debe rechazarse por HTTP.");
        await Expect(page.GetByRole(AriaRole.Alert)).ToBeVisibleAsync();
        await CheckScanCues(page, "[1050,780,440,440]", "[[30],[85],[45,50,45]]");
        await code.FillAsync("MD-012");
        Require(JsonNode.DeepEquals(before, await Snapshot(api, key)), "Un daño sin nota cambió la recepción.");
        await page.GetByTestId("damage-note").FillAsync("Esquina golpeada");
        await submit.ClickAsync();
        await Expect(count).ToHaveTextAsync("12", new() { Timeout = 15_000 });
        await CheckScanCues(page, "[1050,780,440,440,780]", "[[30],[85],[45,50,45],[85]]");
        var state = await Snapshot(api, key);
        var damaged = state["parcels"]!.AsArray().Single(p => (string?)p!["code"] == "MD-012")!;
        Require((int)state["damaged"]! == 1 && (string?)damaged["note"] == "Esquina golpeada",
            "La incidencia registrada no coincide con la lectura.");
        Verified("Entrada manual de bulto dañado y nota persistida");
    }

    private static async Task CheckScanCues(IPage page, string tones, string pulses)
    {
        var observed = await page.EvaluateAsync<string>("() => JSON.stringify(window.scanCues)");
        Require(observed == $"{{\"tones\":{tones},\"pulses\":{pulses}}}", $"Señales inesperadas del terminal: {observed}");
    }

    private async Task Close(IPage page, IAPIRequestContext api, Guid key)
    {
        await page.GetByTestId("history-open").First.ClickAsync();
        var item = page.GetByRole(AriaRole.Dialog).GetByText(new Regex("MD-012")).First;
        await Expect(item).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        await page.GetByTestId("close-reception").First.ClickAsync();
        await page.GetByTestId("confirm-close").ClickAsync();
        var timer = Stopwatch.StartNew();
        while (!(bool)(await Snapshot(api, key))["closed"]!)
        {
            Require(timer.Elapsed < TimeSpan.FromSeconds(10), "La API sigue devolviendo la recepción abierta.");
            await Task.Delay(150);
        }
        Verified("Cierre en escritorio persistido para la sesión compartida");
    }

    private async Task Presentation(IPage page)
    {
        await page.GotoAsync(new Uri(options.Site, "/presentacion/").AbsoluteUri, Navigation);
        var cover = page.Locator("#turno");
        await Expect(cover.GetByText("Para Improving Logistics & Consulting", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(cover.GetByText("Juan Mauricio Piano Monzó", new() { Exact = false })).ToBeVisibleAsync();
        await page.GotoAsync(new Uri(options.Site, "/presentacion/#caso").AbsoluteUri, Navigation);
        var pair = page.GetByRole(AriaRole.Button, new() { Name = "Enlazar terminal móvil" });
        await pair.ClickAsync();
        var slideQr = page.FrameLocator("#pair-panel").GetByTestId("pair-qr");
        var slideUrl = new Uri(QrCamera.Decode(QrCamera.ReadScreenshot(await CaptureQr(slideQr))));
        var slideQuery = HttpUtility.ParseQueryString(slideUrl.Query);
        Require(slideUrl.GetLeftPart(UriPartial.Authority) == options.Site.GetLeftPart(UriPartial.Authority) &&
            slideQuery["view"] == "operario" && slideQuery["scan"] == "1", "El QR de la diapositiva debe abrir el lector.");
        var slideSession = await Snapshot(page.Context.APIRequest, Guid.Parse(slideQuery["session"]!));
        Require((int)slideSession["received"]! == 10, "Enlazar desde la diapositiva no debe registrar el bulto.");
        await page.GetByRole(AriaRole.Button, new() { Name = "Volver a la etiqueta MD-011" }).ClickAsync();
        await Expect(pair).ToBeFocusedAsync();
        await page.GotoAsync(new Uri(options.Site, "/presentacion/#concurrencia").AbsoluteUri, Navigation);
        await page.GetByRole(AriaRole.Button, new() { Name = "Lanzar 20 lecturas" }).ClickAsync();
        await Expect(page.Locator("#news")).ToHaveTextAsync("1", new() { Timeout = 20_000 });
        await Expect(page.Locator("#dupes")).ToHaveTextAsync("19");
        await Expect(page.Locator("#events")).ToHaveTextAsync("1");
        await Photo(page, "presentacion-concurrencia.png");
        Verified("La presentación ejecuta veinte lecturas y muestra un solo evento");
        var firstSession = await RaceInPresentation(page);
        var secondSession = await RaceInPresentation(page);
        Require(firstSession != secondSession, "Los dos intentos de la presentación comparten una sesión.");
        Verified("Dos ensayos de la presentación abren agendas distintas con una decisión ganadora cada una");
    }

    private async Task<Guid> RaceInPresentation(IPage page)
    {
        await page.GotoAsync(new Uri(options.Site, "/presentacion/#supervisores").AbsoluteUri, Navigation);
        var decisions = new ConcurrentQueue<IResponse>();
        void Observe(object? _, IResponse response)
        {
            if (response.Request.Method == "POST" && response.Url.EndsWith("/shift/decisions", StringComparison.Ordinal))
                decisions.Enqueue(response);
        }
        var log = page.Locator("#race-log");
        page.Response += Observe;
        try
        {
            await page.GetByRole(AriaRole.Button, new() { Name = "Confirmar los dos planes" }).ClickAsync();
            await Expect(log).ToBeVisibleAsync(new() { Timeout = 20_000 });
        }
        finally { page.Response -= Observe; }
        var replies = decisions.ToArray();
        Require(replies.Select(x => x.Status).Order().SequenceEqual([200, 412]),
            "El experimento debe recibir un HTTP 200 y un HTTP 412 reales.");
        var linked = new Uri(options.Site, (await log.GetAttributeAsync("href"))!);
        var query = System.Web.HttpUtility.ParseQueryString(linked.Query);
        Require(query["view"] == "turno" && linked.GetLeftPart(UriPartial.Authority) == options.Site.GetLeftPart(UriPartial.Authority),
            "El enlace de resultados no apunta a la agenda de la demo.");
        Require(Guid.TryParse(query["session"], out var key), "Falta la sesión del experimento en el enlace.");
        var resource = new Uri(options.Site, $"/api/sessions/{key}/shift");
        foreach (var response in replies)
        {
            Require(response.Url == resource.AbsoluteUri + "/decisions"
                && await response.Request.HeaderValueAsync("if-match") == "\"1\"",
                "Las dos decisiones deben referirse al mismo turno y revisión.");
            var strategy = (string)JsonNode.Parse(response.Request.PostData!)!["strategy"]!;
            await Expect(page.Locator("#" + strategy + "-status")).ToHaveTextAsync("HTTP " + response.Status);
        }
        await Expect(page.Locator("#shift-result")).ToContainTextAsync("1 decisión guardada");
        var winner = JsonNode.Parse(replies.Single(x => x.Status == 200).Request.PostData!)!;
        await log.ClickAsync();
        await Expect(page.GetByTestId("shift-revision")).ToHaveTextAsync("2");
        var current = System.Web.HttpUtility.ParseQueryString(new Uri(page.Url).Query);
        Require(current["session"] == key.ToString() && current["view"] == "turno",
            "La agenda abierta no corresponde a la sesión del experimento.");
        var state = await ReadShift(page.Context.APIRequest, resource);
        var eventLog = state["history"]!.AsArray();
        Require(eventLog.Count == 1 && (string?)eventLog[0]!["strategy"] == (string?)winner["strategy"]
            && (string?)eventLog[0]!["reason"] == (string?)winner["reason"], "La agenda enlazada no conserva la decisión ganadora.");
        await Expect(page.GetByTestId("shift-history")).ToContainTextAsync((string)winner["reason"]!);
        return key;
    }

    private async Task Tablet(IPlaywright playwright)
    {
        await using var browser = await playwright.Webkit.LaunchAsync();
        await using var tablet = await browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 820, Height = 1180 }, IsMobile = true,
            HasTouch = true, ReducedMotion = ReducedMotion.Reduce
        });
        var response = await tablet.APIRequest.PostAsync(new Uri(options.Site, "/api/sessions").AbsoluteUri);
        Require(response.Status == 201, $"La creación de sesión en WebKit devolvió HTTP {response.Status}.");
        var seed = JsonNode.Parse(await response.TextAsync())!;
        var key = Guid.Parse((string)seed["id"]!);
        var page = await Page(tablet, new Uri(options.Site, $"?session={key}&view=operario"));
        await page.EvaluateAsync("""
            () => {
                Object.defineProperty(window, 'AudioContext', {value: undefined});
                Object.defineProperty(navigator, 'vibrate', {value: undefined});
            }
            """);
        await page.GetByRole(AriaRole.Button, new() { Name = "Probar con una etiqueta de ejemplo" }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Probar un duplicado MD-001" }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Usar MD-001 en el terminal" }).ClickAsync();
        await Expect(page.GetByTestId("manual-code")).ToHaveValueAsync("MD-001");
        Require(JsonNode.DeepEquals(seed, await Snapshot(tablet.APIRequest, key)), "Elegir el ejemplo cambió la recepción.");
        await page.GetByTestId("submit-scan").ClickAsync();
        await Expect(page.GetByTestId("scan-feedback")).ToContainTextAsync("MD-001 ya estaba registrado");
        Require(JsonNode.DeepEquals(seed, await Snapshot(tablet.APIRequest, key)), "El duplicado de ejemplo cambió la recepción.");
        await page.GetByTestId("manual-code").FillAsync("MD-011");
        await page.GetByTestId("submit-scan").ClickAsync();
        await Expect(page.GetByTestId("scan-feedback")).ToContainTextAsync("MD-011");
        Require((int)(await Snapshot(tablet.APIRequest, key))["received"]! == 11, "Contador incorrecto en WebKit.");
        await CheckLayout(page);
        await Photo(page, "terminal-tablet-webkit.png");
        Verified("WebKit a tamaño tablet registra un bulto mediante el teclado");
    }

    private async Task<IPage> Page(IBrowserContext context, Uri target)
    {
        var page = await context.NewPageAsync();
        page.PageError += (_, error) => errors.Enqueue(error);
        await page.GotoAsync(target.AbsoluteUri, Navigation);
        return page;
    }

    private static async Task CheckLayout(IPage page) =>
        Require(await page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= innerWidth"),
            "Hay desbordamiento horizontal en el terminal.");

    private async Task<JsonNode> Snapshot(IAPIRequestContext api, Guid key)
    {
        var response = await api.GetAsync(new Uri(options.Site, $"/api/sessions/{key}").AbsoluteUri);
        Require(response.Ok, $"La lectura de la recepción devolvió HTTP {response.Status}.");
        return JsonNode.Parse(await response.TextAsync())!;
    }

    private async Task Photo(IPage page, string name)
    {
        if (options.Screenshots is null) return;
        Directory.CreateDirectory(options.Screenshots);
        await page.ScreenshotAsync(new()
        {
            Path = Path.Combine(options.Screenshots, name), Animations = ScreenshotAnimations.Disabled
        });
    }

    private void Verified(string check)
    {
        checks.Add(check);
        Console.WriteLine("OK  " + check);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private async Task Report(string? error)
    {
        if (options.Json is null) return;
        var report = new { utc = DateTimeOffset.UtcNow, @base = options.Site.AbsoluteUri,
            browser = "Chromium con cámara virtual", webkit = options.WebKit, passed = error is null,
            checks, error };
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(options.Json))!);
        await File.WriteAllTextAsync(options.Json, JsonSerializer.Serialize(report,
            new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
    }
}
