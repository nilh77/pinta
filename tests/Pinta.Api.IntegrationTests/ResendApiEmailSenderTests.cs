using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Pinta.Modules.Notifications;
using Pinta.Modules.Notifications.Features.Outbox;
using Pinta.Modules.Notifications.Features.SendEmail;

namespace Pinta.Api.IntegrationTests;

/// <summary>Real delivery through Resend's API (production), because Railway blocks outgoing SMTP.</summary>
public class ResendApiEmailSenderTests
{
    [Fact]
    public async Task An_email_goes_to_Resend_with_the_key_and_the_sender()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK);
        var sender = Sender(handler);

        await sender.SendAsync("ana@example.pt", "Recebemos o seu pedido", "<p>Olá</p>", CancellationToken.None);

        Assert.Equal("https://api.resend.com/emails", handler.Request!.RequestUri!.ToString());
        Assert.Equal(("Bearer", "re_test"), (handler.Request.Headers.Authorization!.Scheme, handler.Request.Headers.Authorization.Parameter));
        var body = JsonDocument.Parse(handler.Body!).RootElement;
        Assert.Equal("Pinta <ola@olapinta.pt>", body.GetProperty("from").GetString());
        Assert.Equal("ana@example.pt", body.GetProperty("to")[0].GetString());
        Assert.Equal(("Recebemos o seu pedido", "<p>Olá</p>"), (body.GetProperty("subject").GetString(), body.GetProperty("html").GetString()));
    }

    [Fact]
    public async Task A_rejected_email_throws_without_the_key_so_Hangfire_retries()
    {
        var sender = Sender(new RecordingHandler(HttpStatusCode.Forbidden, """{"name":"validation_error","message":"The olapinta.pt domain is not verified."}"""));

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => sender.SendAsync("ana@example.pt", "s", "h", CancellationToken.None));

        Assert.Equal(HttpStatusCode.Forbidden, error.StatusCode);
        Assert.Contains("not verified", error.Message);
        Assert.DoesNotContain("re_test", error.Message);
    }

    [Fact]
    public void Resend_is_chosen_by_configuration_and_needs_its_key()
    {
        var chosen = Services(new Dictionary<string, string?> { ["Email:Provider"] = "ResendApi", ["Email:ResendApi:ApiKey"] = "re_test" });
        var missing = Services(new Dictionary<string, string?> { ["Email:Provider"] = "ResendApi" });

        Assert.IsType<ResendApiEmailSender>(chosen.GetRequiredService<IMailTransport>());
        Assert.Throws<OptionsValidationException>(() => missing.GetRequiredService<IOptions<ResendApiOptions>>().Value);
    }

    private static ResendApiEmailSender Sender(HttpMessageHandler handler) =>
        new(new HttpClient(handler), Options.Create(new ResendApiOptions { ApiKey = "re_test" }),
            Options.Create(new SmtpOptions { From = "Pinta <ola@olapinta.pt>" }));

    private static ServiceProvider Services(Dictionary<string, string?> settings)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(settings);
        builder.AddNotificationsModule();
        return builder.Services.BuildServiceProvider();
    }

    private sealed class RecordingHandler(HttpStatusCode status, string response = """{"id":"email-1"}""") : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(response) };
        }
    }
}
