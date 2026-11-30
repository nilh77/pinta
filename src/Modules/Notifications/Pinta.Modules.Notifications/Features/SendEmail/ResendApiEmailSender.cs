using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Pinta.Modules.Notifications.Features.Outbox;

namespace Pinta.Modules.Notifications.Features.SendEmail;

/// <summary>
/// <c>Email:ResendApi:*</c>: real delivery through Resend (docs/integrations.md). Railway blocks outgoing SMTP, so it goes
/// over HTTPS; the sender address (<c>Email:From</c>) must belong to a domain verified in Resend.
/// </summary>
public sealed class ResendApiOptions
{
    public const string ProviderName = "ResendApi";

    public string? ApiKey { get; set; }
    public Uri BaseUrl { get; set; } = new("https://api.resend.com");
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    public static bool IsSelected(IConfiguration configuration) =>
        string.Equals(configuration["Email:Provider"], ProviderName, StringComparison.OrdinalIgnoreCase);
}

/// <summary>POST /emails; anything but 2xx throws, so the outbox records it and Hangfire retries.</summary>
public sealed class ResendApiEmailSender(HttpClient http, IOptions<ResendApiOptions> options, IOptions<SmtpOptions> email) : IMailTransport
{
    public async Task SendAsync(string to, string subject, string html, CancellationToken cancellationToken)
    {
        var resend = options.Value;
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(resend.BaseUrl, "/emails"))
        {
            // Resend takes the sender as "Name <address>", the same form as Email:From.
            Content = JsonContent.Create(new { from = email.Value.From, to = new[] { to }, subject, html }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", resend.ApiKey);

        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            // The body is Resend's error message; it never echoes the key.
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(
                $"Resend answered {(int)response.StatusCode}: {(body.Length > 300 ? body[..300] : body)}", null, response.StatusCode);
        }
    }
}
