using Microsoft.Extensions.Configuration;

namespace Pinta.SharedKernel.Http;

/// <summary>Links to the web app for emails (<c>Web:BaseUrl</c>; the web app proxies /api to the API).</summary>
public sealed class WebLinks(IConfiguration configuration)
{
    private string Web => (configuration["Web:BaseUrl"] ?? "http://localhost:3000").TrimEnd('/');

    public string ClientJob(Guid jobId, Locale locale) => $"{Web}/{Lang(locale)}/mis-trabajos/{jobId}";

    public string AdminJob(Guid jobId, Locale locale) => $"{Web}/{Lang(locale)}/admin/trabajos/{jobId}";

    public string PainterJob(Guid jobId, Locale locale) => $"{Web}/{Lang(locale)}/pintor/trabajos/{jobId}";

    public string PainterHome(Locale locale) => $"{Web}/{Lang(locale)}/pintor";

    public string AdminReviews(Locale locale) => $"{Web}/{Lang(locale)}/admin/revision";

    public string AdminPainters(Locale locale) => $"{Web}/{Lang(locale)}/admin/pintores";

    public string AdminSettings(Locale locale) => $"{Web}/{Lang(locale)}/admin/ajustes";

    public string PainterVisit(Guid jobId, Locale locale) => $"{Web}/{Lang(locale)}/pintor/visitas/{jobId}";

    public string Support(Locale locale) => $"{Web}/{Lang(locale)}/soporte";

    public string Review(string token, Locale locale) => $"{Web}/{Lang(locale)}/valorar/{token}";

    private static string Lang(Locale locale) => locale.ToString().ToLowerInvariant();
}
