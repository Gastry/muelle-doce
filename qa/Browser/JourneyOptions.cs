namespace MuelleDoce.Acceptance;

internal sealed record JourneyOptions(Uri Site, string? Json, string? Screenshots, bool WebKit, bool Presentation)
{
    public const string Usage =
        "dotnet run --project qa/Browser -- --base URL [--webkit] [--presentacion] [--json ARCHIVO] [--screenshots CARPETA]";

    public static JourneyOptions Parse(string[] args)
    {
        string? origin = null, json = null, screenshots = null;
        bool webkit = false, presentation = false;
        for (int i = 0; i < args.Length; i++)
        {
            string value()
            {
                if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    throw new ArgumentException($"Falta el valor para {args[i]}.");
                return args[++i];
            }
            switch (args[i])
            {
                case "--base": origin = value(); break;
                case "--json": json = value(); break;
                case "--screenshots": screenshots = value(); break;
                case "--webkit": webkit = true; break;
                case "--presentacion": presentation = true; break;
                default: throw new ArgumentException($"Opción desconocida: {args[i]}");
            }
        }
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var site) ||
            (site.Scheme != "https" && !(site.Scheme == "http" && site.IsLoopback)) ||
            site.AbsolutePath != "/" || !string.IsNullOrEmpty(site.Query + site.Fragment + site.UserInfo))
            throw new ArgumentException("Indica en --base un origen HTTPS o localhost.");
        return new(site, json, screenshots, webkit, presentation);
    }
}
