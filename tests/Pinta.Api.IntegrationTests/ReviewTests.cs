using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pinta.Modules.Notifications.Contracts;
using Pinta.Modules.Notifications.Data;

namespace Pinta.Api.IntegrationTests;

/// <summary>C5.9, P2.4, A4.4: clients rate the painter once, through a link that arrives when the job closes.</summary>
public class ReviewTests(PintaApiFactory factory)
{
    private async Task<(AssignmentTestsSetup Setup, string Token)> ClosedAsync()
    {
        var s = await TestAssignments.ScheduledAsync(factory);
        await s.Painter.PostAsJsonAsync($"/api/painter/jobs/{s.Job.JobId}/start", new { }, ApiClient.Json);
        await s.Painter.PostAsJsonAsync($"/api/painter/jobs/{s.Job.JobId}/finish",
            new { fileIds = await PainterJobTests.UploadResultsAsync(s.Painter, s.Job.JobId, 3) }, ApiClient.Json);
        var balance = await (await TestPayments.CreateAsync(s.Job.Client, s.Job.JobId, "balance")).ReadJsonAsync();
        await FakeStripe.SendAsync(factory.CreateClient(), "payment_intent.succeeded",
            FakeStripe.Succeeded(TestPayments.IntentId(balance), balance.GetProperty("amountCents").GetInt64()));

        var email = Assert.Single(factory.Emails.To<ReviewRequestedEmail>(s.Job.Email));
        Assert.Contains("/valorar/", email.ReviewUrl);
        return (new AssignmentTestsSetup(s.Job.JobId, s.Job.Code, s.Job.Client, s.Painter, s.Admin, s.PainterId), email.ReviewUrl.Split('/').Last());
    }

    private sealed record AssignmentTestsSetup(Guid JobId, string Code, HttpClient Client, HttpClient Painter, HttpClient Admin, Guid PainterId);

    private async Task<List<NotificationKind>> NoticesAsync(string jobCode)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<NotificationsDbContext>().Notifications.AsNoTracking()
            .Where(n => n.JobCode == jobCode).Select(n => n.Kind).ToListAsync();
    }

    [Fact]
    public async Task C5_9_the_client_rates_once_through_the_link_and_other_clients_see_the_average()
    {
        var (s, token) = await ClosedAsync();
        Assert.Contains(NotificationKind.ReviewRequested, await NoticesAsync(s.Code));

        // Both the client and the painter (P2.4) get the same link while it is not used.
        var clientJob = await (await s.Client.GetAsync($"/api/jobs/{s.JobId}")).ReadJsonAsync();
        var painterJob = await (await s.Painter.GetAsync($"/api/painter/jobs/{s.JobId}")).ReadJsonAsync();
        Assert.EndsWith(token, clientJob.GetProperty("reviewUrl").GetString());
        Assert.EndsWith(token, painterJob.GetProperty("reviewUrl").GetString());

        // The page works without a session.
        var anonymous = await ApiClient.CreateAsync(factory);
        var page = await (await anonymous.GetAsync($"/api/reviews/{token}")).ReadJsonAsync();
        Assert.False(page.GetProperty("submitted").GetBoolean());
        Assert.False(string.IsNullOrEmpty(page.GetProperty("painterFirstName").GetString()));
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync("/api/reviews/not-a-token")).StatusCode);

        await ProblemAssert.HasCodeAsync(
            await anonymous.PostAsJsonAsync($"/api/reviews/{token}", new { rating = 6 }, ApiClient.Json), HttpStatusCode.UnprocessableEntity, "validation_failed");
        var submitted = await anonymous.PostAsJsonAsync($"/api/reviews/{token}", new { rating = 4, comment = "  Muito limpo e pontual.  " }, ApiClient.Json);
        Assert.Equal(HttpStatusCode.NoContent, submitted.StatusCode);
        await ProblemAssert.HasCodeAsync(
            await anonymous.PostAsJsonAsync($"/api/reviews/{token}", new { rating = 1 }, ApiClient.Json), HttpStatusCode.Conflict, "concurrency_conflict");
        Assert.True((await (await anonymous.GetAsync($"/api/reviews/{token}")).ReadJsonAsync()).GetProperty("submitted").GetBoolean());

        Assert.Contains(NotificationKind.ReviewReceived, await NoticesAsync(s.Code));
        var after = await (await s.Client.GetAsync($"/api/jobs/{s.JobId}")).ReadJsonAsync();
        Assert.Equal(System.Text.Json.JsonValueKind.Null, after.GetProperty("reviewUrl").ValueKind);
        var rating = after.GetProperty("painter").GetProperty("rating");
        Assert.Equal((4m, 1), (rating.GetProperty("average").GetDecimal(), rating.GetProperty("count").GetInt32()));
        Assert.Equal("Muito limpo e pontual.", Assert.Single(rating.GetProperty("comments").EnumerateArray()).GetProperty("comment").GetString());
    }

    [Fact]
    public async Task A4_4_the_admin_hides_a_comment_and_the_rating_still_counts()
    {
        var (s, token) = await ClosedAsync();
        var anonymous = await ApiClient.CreateAsync(factory);
        (await anonymous.PostAsJsonAsync($"/api/reviews/{token}", new { rating = 2, comment = "Comentário ofensivo" }, ApiClient.Json)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Forbidden, (await s.Client.GetAsync($"/api/admin/painter-reviews?painterId={s.PainterId}")).StatusCode);
        var list = await (await s.Admin.GetAsync($"/api/admin/painter-reviews?painterId={s.PainterId}")).ReadJsonAsync();
        var review = Assert.Single(list.GetProperty("items").EnumerateArray());
        Assert.Equal(s.Code, review.GetProperty("jobCode").GetString());
        var id = review.GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.NoContent, (await s.Admin.PostAsJsonAsync($"/api/admin/painter-reviews/{id}/hide", new { }, ApiClient.Json)).StatusCode);
        var hidden = await (await s.Admin.GetAsync($"/api/admin/painter-reviews?painterId={s.PainterId}")).ReadJsonAsync();
        Assert.True(Assert.Single(hidden.GetProperty("items").EnumerateArray()).GetProperty("commentHidden").GetBoolean());
        var rating = (await (await s.Client.GetAsync($"/api/jobs/{s.JobId}")).ReadJsonAsync()).GetProperty("painter").GetProperty("rating");
        Assert.Equal((1, 0), (rating.GetProperty("count").GetInt32(), rating.GetProperty("comments").GetArrayLength()));

        Assert.Equal(HttpStatusCode.NoContent, (await s.Admin.PostAsJsonAsync($"/api/admin/painter-reviews/{id}/show", new { }, ApiClient.Json)).StatusCode);
        var shown = (await (await s.Client.GetAsync($"/api/jobs/{s.JobId}")).ReadJsonAsync()).GetProperty("painter").GetProperty("rating");
        Assert.Equal(1, shown.GetProperty("comments").GetArrayLength());
    }
}
