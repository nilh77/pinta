using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pinta.Modules.Notifications.Contracts;
using Pinta.Modules.Notifications.Data;

namespace Pinta.Api.IntegrationTests;

/// <summary>T1.1, T1.2, A6.1: clients and painters report problems; the admins answer, close and reopen them.</summary>
public class SupportTicketTests(PintaApiFactory factory)
{
    private async Task<List<(Guid UserId, NotificationKind Kind)>> NoticesAsync(Guid ticketId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var id = ticketId.ToString();
        var rows = await scope.ServiceProvider.GetRequiredService<NotificationsDbContext>().Notifications.AsNoTracking()
            .Where(n => n.Kind == NotificationKind.TicketOpened || n.Kind == NotificationKind.TicketReplied || n.Kind == NotificationKind.TicketAnswered)
            .ToListAsync();
        return [.. rows.Where(n => n.Data.GetValueOrDefault("ticketId") == id).Select(n => (n.UserId, n.Kind))];
    }

    private static async Task<Guid> UserIdAsync(HttpClient client) =>
        (await (await client.GetAsync("/api/auth/me")).ReadJsonAsync()).GetProperty("id").GetGuid();

    private static Task<HttpResponseMessage> ReportAsync(HttpClient client, string message, Guid? screenshot = null) =>
        client.PostAsJsonAsync("/api/support/tickets",
            new { message, page = "https://olapinta.pt/pt/mis-trabajos", userAgent = "Mozilla/5.0 (iPhone)", screenshotFileId = screenshot }, ApiClient.Json);

    [Fact]
    public async Task T1_1_A6_1_a_client_reports_with_a_screenshot_and_the_admin_answers_closes_and_reopens()
    {
        var client = await ApiClient.CreateAsync(factory);
        var email = TestData.UniqueEmail();
        await client.RegisterAsync(email);
        var admin = await ApiClient.CreateAdminAsync(factory);

        var upload = await (await client.PostAsJsonAsync("/api/support/screenshot-url", new { contentType = "image/png", sizeBytes = 2048 }, ApiClient.Json)).ReadJsonAsync();
        (await MediaTests.UploadToStorageAsync(upload, new byte[2048], "image/png")).EnsureSuccessStatusCode();
        await ProblemAssert.HasCodeAsync(await ReportAsync(client, "curto"), HttpStatusCode.UnprocessableEntity, "validation_failed");

        var created = await ReportAsync(client, "O botão de pagar não responde.\nTentei duas vezes.", upload.GetProperty("fileId").GetGuid());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var ticket = await created.ReadJsonAsync();
        var id = ticket.GetProperty("id").GetGuid();
        Assert.Equal("open", ticket.GetProperty("status").GetString());
        Assert.Contains(await NoticesAsync(id), n => n.Kind == NotificationKind.TicketOpened);

        // The admin sees it first in «Abiertos», with who sent it and the context.
        var open = await (await admin.GetAsync("/api/admin/tickets?status=open")).ReadJsonAsync();
        var row = open.EnumerateArray().Single(t => t.GetProperty("id").GetGuid() == id);
        Assert.Equal((email, "client", "O botão de pagar não responde."),
            (row.GetProperty("userEmail").GetString(), row.GetProperty("role").GetString(), row.GetProperty("firstLine").GetString()));
        var detail = await (await admin.GetAsync($"/api/admin/tickets/{id}")).ReadJsonAsync();
        Assert.Equal("Mozilla/5.0 (iPhone)", detail.GetProperty("userAgent").GetString());
        Assert.False(string.IsNullOrEmpty(detail.GetProperty("screenshot").GetProperty("url").GetString()));

        // Only the owner and the admins see it.
        var stranger = await ApiClient.CreateAsync(factory);
        await stranger.RegisterAsync(TestData.UniqueEmail());
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/support/tickets/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/admin/tickets")).StatusCode);

        var answered = await admin.PostAsJsonAsync($"/api/admin/tickets/{id}/messages", new { text = "Já corrigimos. Pode tentar de novo?" }, ApiClient.Json);
        Assert.Equal(HttpStatusCode.OK, answered.StatusCode);
        var clientId = await UserIdAsync(client);
        Assert.Contains(await NoticesAsync(id), n => n.UserId == clientId && n.Kind == NotificationKind.TicketAnswered);
        Assert.Equal("Já corrigimos. Pode tentar de novo?", Assert.Single(factory.Emails.To<TicketAnsweredEmail>(email)).Answer);

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/support/tickets/{id}/messages", new { text = "Funcionou, obrigado!" }, ApiClient.Json)).StatusCode);
        Assert.Contains(await NoticesAsync(id), n => n.Kind == NotificationKind.TicketReplied);
        var mine = await (await client.GetAsync($"/api/support/tickets/{id}")).ReadJsonAsync();
        Assert.Equal([false, true, false], mine.GetProperty("messages").EnumerateArray().Select(m => m.GetProperty("fromStaff").GetBoolean()));

        Assert.Equal("closed", (await (await admin.PostAsJsonAsync($"/api/admin/tickets/{id}/close", new { }, ApiClient.Json)).ReadJsonAsync()).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync($"/api/admin/tickets/{id}/close", new { }, ApiClient.Json)).StatusCode);
        await ProblemAssert.HasCodeAsync(
            await client.PostAsJsonAsync($"/api/support/tickets/{id}/messages", new { text = "Mais uma coisa" }, ApiClient.Json), HttpStatusCode.Conflict, "invalid_transition");
        Assert.Contains((await (await admin.GetAsync("/api/admin/tickets?status=closed")).ReadJsonAsync()).EnumerateArray(), t => t.GetProperty("id").GetGuid() == id);
        Assert.Equal("open", (await (await admin.PostAsJsonAsync($"/api/admin/tickets/{id}/reopen", new { }, ApiClient.Json)).ReadJsonAsync()).GetProperty("status").GetString());
    }

    [Fact]
    public async Task T1_1_five_reports_a_day_then_429_and_painters_can_report_too()
    {
        var admin = await ApiClient.CreateAdminAsync(factory);
        var (_, _, link) = await TestPainterAccounts.CreateAsync(factory, admin);
        var painter = await TestPainterAccounts.SignUpAsync(factory, link);

        for (var i = 1; i <= 5; i++)
        {
            Assert.Equal(HttpStatusCode.Created, (await ReportAsync(painter, $"Problema número {i} na app")).StatusCode);
        }

        await ProblemAssert.HasCodeAsync(await ReportAsync(painter, "Problema número 6 na app"), HttpStatusCode.TooManyRequests, "rate_limited");
        var mine = await (await painter.GetAsync("/api/support/tickets")).ReadJsonAsync();
        Assert.Equal(5, mine.GetArrayLength());
        var first = mine.EnumerateArray().First().GetProperty("id").GetGuid();
        Assert.Equal("painter", (await (await admin.GetAsync($"/api/admin/tickets/{first}")).ReadJsonAsync()).GetProperty("role").GetString());
    }
}
