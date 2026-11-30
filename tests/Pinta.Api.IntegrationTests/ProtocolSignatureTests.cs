using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pinta.Modules.Notifications.Contracts;
using Pinta.Modules.Notifications.Data;

namespace Pinta.Api.IntegrationTests;

/// <summary>P2.3: the protocol is signed at the start and at delivery; missing signatures warn, never block.</summary>
public class ProtocolSignatureTests(PintaApiFactory factory)
{
    private static async Task<Guid> UploadSignatureAsync(HttpClient painter, Guid jobId, string stage)
    {
        var response = await painter.PostAsJsonAsync($"/api/painter/jobs/{jobId}/protocol/upload-url?stage={stage}",
            new { contentType = "image/jpeg", sizeBytes = 2048 }, ApiClient.Json);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var upload = await response.ReadJsonAsync();
        (await MediaTests.UploadToStorageAsync(upload, new byte[2048], "image/jpeg")).EnsureSuccessStatusCode();
        return upload.GetProperty("fileId").GetGuid();
    }

    private async Task<List<(Guid UserId, NotificationKind Kind)>> NoticesAsync(string jobCode)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return [.. (await scope.ServiceProvider.GetRequiredService<NotificationsDbContext>().Notifications.AsNoTracking()
            .Where(n => n.JobCode == jobCode).ToListAsync()).Select(n => (n.UserId, n.Kind))];
    }

    private static async Task<Guid> UserIdAsync(HttpClient client) =>
        (await (await client.GetAsync("/api/auth/me")).ReadJsonAsync()).GetProperty("id").GetGuid();

    private static async Task<bool?> ListedMissingAsync(HttpClient admin, string code, bool onlyMissing)
    {
        var page = await (await admin.GetAsync($"/api/admin/jobs?q={code}{(onlyMissing ? "&missingProtocol=true" : "")}")).ReadJsonAsync();
        var row = page.GetProperty("items").EnumerateArray().SingleOrDefault(j => j.GetProperty("code").GetString() == code);
        return row.ValueKind == System.Text.Json.JsonValueKind.Undefined ? null : row.GetProperty("protocolMissing").GetBoolean();
    }

    [Fact]
    public async Task P2_3_the_start_signature_goes_in_before_starting_and_the_client_sees_both()
    {
        var setup = await TestAssignments.ScheduledAsync(factory);
        var id = setup.Job.JobId;
        var protocol = $"/api/painter/jobs/{id}/protocol";

        // Delivery is not signed before the work is under way.
        var early = await setup.Painter.PostAsJsonAsync($"{protocol}/upload-url", new { contentType = "image/jpeg", sizeBytes = 2048 }, ApiClient.Json);
        await ProblemAssert.HasCodeAsync(early, HttpStatusCode.Conflict, "invalid_transition");

        var startFile = await UploadSignatureAsync(setup.Painter, id, "start");
        var submitted = await setup.Painter.PostAsJsonAsync($"{protocol}/submit?stage=start", new { fileIds = new[] { startFile } }, ApiClient.Json);
        Assert.Equal(HttpStatusCode.OK, submitted.StatusCode);
        var receipt = await submitted.ReadJsonAsync();
        Assert.Equal("uploaded", receipt.GetProperty("start").GetProperty("status").GetString());
        Assert.Equal("pending", receipt.GetProperty("status").GetString());
        Assert.False(receipt.GetProperty("canReceive").GetBoolean());
        // A retry with the same files returns the same receipt; other files are a conflict.
        Assert.Equal(HttpStatusCode.OK,
            (await setup.Painter.PostAsJsonAsync($"{protocol}/submit?stage=start", new { fileIds = new[] { startFile } }, ApiClient.Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await setup.Admin.PostAsJsonAsync($"/api/admin/jobs/{id}/protocol/receive-in-person?stage=start", new { }, ApiClient.Json)).StatusCode);

        var client = await (await setup.Job.Client.GetAsync($"/api/jobs/{id}/protocol")).ReadJsonAsync();
        Assert.Equal(startFile, Assert.Single(client.GetProperty("start").GetProperty("files").EnumerateArray()).GetProperty("id").GetGuid());
        Assert.Equal("pending", client.GetProperty("delivery").GetProperty("status").GetString());
        Assert.False(client.GetProperty("start").TryGetProperty("receivedBy", out _));

        var stranger = await ApiClient.CreateAsync(factory);
        await stranger.RegisterAsync(TestData.UniqueEmail());
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/jobs/{id}/protocol")).StatusCode);
        var (_, _, otherLink) = await TestPainterAccounts.CreateAsync(factory, setup.Admin);
        var otherPainter = await TestPainterAccounts.SignUpAsync(factory, otherLink);
        Assert.Equal(HttpStatusCode.NotFound, (await otherPainter.GetAsync(protocol)).StatusCode);

        // Starting with the start signature in raises no protocol notice.
        (await setup.Painter.PostAsJsonAsync($"/api/painter/jobs/{id}/start", new { }, ApiClient.Json)).EnsureSuccessStatusCode();
        Assert.DoesNotContain(await NoticesAsync(setup.Job.Code), n => n.Kind == NotificationKind.ProtocolStartMissing);
        Assert.False(await ListedMissingAsync(setup.Admin, setup.Job.Code, onlyMissing: false));
        Assert.Null(await ListedMissingAsync(setup.Admin, setup.Job.Code, onlyMissing: true));

        // The delivery can be signed on the last day, before marking the job finished.
        var deliveryFile = await UploadSignatureAsync(setup.Painter, id, "delivery");
        Assert.Equal(HttpStatusCode.OK,
            (await setup.Painter.PostAsJsonAsync($"{protocol}/submit?stage=delivery", new { fileIds = new[] { deliveryFile } }, ApiClient.Json)).StatusCode);
        var photos = await PainterJobTests.UploadResultsAsync(setup.Painter, id, 3);
        (await setup.Painter.PostAsJsonAsync($"/api/painter/jobs/{id}/finish", new { fileIds = photos }, ApiClient.Json)).EnsureSuccessStatusCode();
        Assert.DoesNotContain(await NoticesAsync(setup.Job.Code), n => n.Kind == NotificationKind.ProtocolDeliveryMissing);
        var both = await (await setup.Job.Client.GetAsync($"/api/jobs/{id}/protocol")).ReadJsonAsync();
        Assert.Equal("uploaded", both.GetProperty("delivery").GetProperty("status").GetString());
    }

    [Fact]
    public async Task SEC_03_a_confirmed_signature_cannot_be_replaced_nor_reused_for_the_other_stage()
    {
        var setup = await TestAssignments.ScheduledAsync(factory);
        var id = setup.Job.JobId;
        var protocol = $"/api/painter/jobs/{id}/protocol";
        var original = Enumerable.Repeat((byte)7, 2048).ToArray();
        var uploadResponse = await setup.Painter.PostAsJsonAsync($"{protocol}/upload-url?stage=start",
            new { contentType = "image/jpeg", sizeBytes = original.Length }, ApiClient.Json);
        var upload = await uploadResponse.ReadJsonAsync();
        (await MediaTests.UploadToStorageAsync(upload, original, "image/jpeg")).EnsureSuccessStatusCode();
        var fileId = upload.GetProperty("fileId").GetGuid();
        Assert.Equal(HttpStatusCode.OK,
            (await setup.Painter.PostAsJsonAsync($"{protocol}/submit?stage=start", new { fileIds = new[] { fileId } }, ApiClient.Json)).StatusCode);

        // The signed upload is still valid for a few minutes, but the confirmed file no longer lives at its key.
        (await MediaTests.UploadToStorageAsync(upload, Enumerable.Repeat((byte)9, 2048).ToArray(), "image/jpeg")).EnsureSuccessStatusCode();
        var receipt = await (await setup.Admin.GetAsync($"/api/admin/jobs/{id}/protocol")).ReadJsonAsync();
        var url = Assert.Single(receipt.GetProperty("start").GetProperty("files").EnumerateArray()).GetProperty("url").GetString()!;
        using var http = new HttpClient();
        Assert.Equal(original, await http.GetByteArrayAsync(url));
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var file = await scope.ServiceProvider.GetRequiredService<Pinta.Modules.Media.Data.MediaDbContext>().Files.AsNoTracking().SingleAsync(f => f.Id == fileId);
            Assert.StartsWith("sealed/", file.StorageKey);
            Assert.Equal(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(original)), file.Sha256);
        }

        // The same file never counts as the delivery signature too.
        (await setup.Painter.PostAsJsonAsync($"/api/painter/jobs/{id}/start", new { }, ApiClient.Json)).EnsureSuccessStatusCode();
        var reused = await setup.Painter.PostAsJsonAsync($"{protocol}/submit?stage=delivery", new { fileIds = new[] { fileId } }, ApiClient.Json);
        var problem = await ProblemAssert.HasCodeAsync(reused, HttpStatusCode.UnprocessableEntity, "validation_failed");
        Assert.True(problem.GetProperty("errors").TryGetProperty("fileIds", out _));
    }

    [Fact]
    public async Task P2_3_starting_and_finishing_without_signatures_warns_but_never_blocks()
    {
        var setup = await TestAssignments.ScheduledAsync(factory);
        var id = setup.Job.JobId;
        var painterUser = await UserIdAsync(setup.Painter);

        (await setup.Painter.PostAsJsonAsync($"/api/painter/jobs/{id}/start", new { }, ApiClient.Json)).EnsureSuccessStatusCode();
        var started = await NoticesAsync(setup.Job.Code);
        Assert.Contains(started, n => n.UserId == painterUser && n.Kind == NotificationKind.ProtocolStartMissing);
        Assert.True(started.Count(n => n.Kind == NotificationKind.ProtocolStartMissing) > 1); // the painter and the admins
        var status = await (await setup.Painter.GetAsync($"/api/painter/jobs/{id}/protocol")).ReadJsonAsync();
        Assert.True(status.GetProperty("start").GetProperty("missing").GetBoolean());
        Assert.True(status.GetProperty("canReceive").GetBoolean());
        Assert.False(status.GetProperty("missing").GetBoolean());
        Assert.True(await ListedMissingAsync(setup.Admin, setup.Job.Code, onlyMissing: true));

        var photos = await PainterJobTests.UploadResultsAsync(setup.Painter, id, 3);
        (await setup.Painter.PostAsJsonAsync($"/api/painter/jobs/{id}/finish", new { fileIds = photos }, ApiClient.Json)).EnsureSuccessStatusCode();
        Assert.Contains(await NoticesAsync(setup.Job.Code), n => n.UserId == painterUser && n.Kind == NotificationKind.ProtocolDeliveryMissing);

        // The admin records both papers by hand; the job leaves the «Sin protocolo» filter.
        foreach (var stage in new[] { "start", "delivery" })
        {
            Assert.Equal(HttpStatusCode.OK,
                (await setup.Admin.PostAsJsonAsync($"/api/admin/jobs/{id}/protocol/receive-in-person?stage={stage}", new { }, ApiClient.Json)).StatusCode);
        }

        Assert.Null(await ListedMissingAsync(setup.Admin, setup.Job.Code, onlyMissing: true));
        Assert.False(await ListedMissingAsync(setup.Admin, setup.Job.Code, onlyMissing: false));
        var client = await (await setup.Job.Client.GetAsync($"/api/jobs/{id}/protocol")).ReadJsonAsync();
        Assert.Equal("received_in_person", client.GetProperty("start").GetProperty("status").GetString());
    }
}
