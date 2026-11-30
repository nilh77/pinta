using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pinta.Modules.Media.Data;
using Pinta.Modules.Media.Contracts;
using Pinta.Modules.Payments.Data;

namespace Pinta.Api.IntegrationTests;

/// <summary>A host of its own with two-step verification mandatory for admins and a clock the tests move (SEC-08).</summary>
public sealed class SecureHost : IAsyncLifetime
{
    public TestClock Clock { get; } = new();

    public PintaApiFactory Factory { get; private set; } = default!;

    public async ValueTask InitializeAsync()
    {
        Factory = new PintaApiFactory
        {
            Clock = Clock,
            Settings = new Dictionary<string, string> { ["Identity:AdminTwoFactorRequired"] = "true" },
        };
        await Factory.InitializeAsync();
    }

    public async ValueTask DisposeAsync() => await Factory.DisposeAsync();

    /// <summary>A new admin, signed in with two-step verification on; the clock is back at the real time for the TOTP codes.</summary>
    public async Task<(HttpClient Client, string Email, string Key)> EnrolledAdminAsync()
    {
        Clock.Now = DateTimeOffset.UtcNow;
        var email = await TwoFactor.CreateAdminAsync(Factory);
        var client = await ApiClient.CreateAsync(Factory);
        await client.LoginAsync(email, TestData.Password);
        var (key, _) = await TwoFactor.EnrolAsync(client);
        return (client, email, key);
    }
}

/// <summary>S1, SEC-08: mandatory two-step verification, re-authentication window and the admins' absolute session.</summary>
public class AdminSessionTests(SecureHost host) : IClassFixture<SecureHost>
{
    private PintaApiFactory Factory => host.Factory;

    [Fact]
    public async Task S1_SEC_08_an_admin_without_two_step_verification_can_only_set_it_up()
    {
        host.Clock.Now = DateTimeOffset.UtcNow;
        var email = await TwoFactor.CreateAdminAsync(Factory);
        var admin = await ApiClient.CreateAsync(Factory);
        Assert.Equal(HttpStatusCode.OK, (await admin.LoginAsync(email, TestData.Password)).StatusCode);

        await ProblemAssert.HasCodeAsync(await admin.GetAsync("/api/admin/jobs"), HttpStatusCode.Forbidden, "two_factor_setup_required");
        await ProblemAssert.HasCodeAsync(await admin.GetAsync("/api/admin/deletion-requests"), HttpStatusCode.Forbidden, "two_factor_setup_required");
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/hangfire")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/auth/2fa")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/auth/me")).StatusCode);
        // Endpoints shared with clients do not count the admin role either (seeded file and receipt).
        var (fileUrl, receiptUrl) = await SeededFileAndReceiptAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(fileUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(receiptUrl)).StatusCode);

        await TwoFactor.EnrolAsync(admin);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(fileUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(receiptUrl)).StatusCode);

        // The same session goes on, also after the security stamp check (every minute) rebuilds it.
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/jobs")).StatusCode);
        host.Clock.Advance(TimeSpan.FromMinutes(2));
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/jobs")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/hangfire")).StatusCode);
    }

    private async Task<(string FileUrl, string ReceiptUrl)> SeededFileAndReceiptAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var file = await scope.ServiceProvider.GetRequiredService<MediaDbContext>().Files.AsNoTracking()
            .FirstAsync(f => f.Confirmed && f.Context != MediaContext.SignedProtocol);
        var payment = await scope.ServiceProvider.GetRequiredService<PaymentsDbContext>().Payments.AsNoTracking()
            .FirstAsync(p => p.PaidAt != null && p.ReceiptNumber != null);
        return ($"/api/media/{file.Id}/url", $"/api/jobs/{payment.JobId}/payments/{payment.Id}/receipt");
    }

    [Fact]
    public async Task S1_SEC_08_an_admin_session_ends_12_hours_after_the_login_and_a_client_session_does_not()
    {
        var (admin, _, _) = await host.EnrolledAdminAsync();
        var client = await ApiClient.CreateAsync(Factory);
        await client.RegisterAsync(TestData.UniqueEmail());

        host.Clock.Advance(TimeSpan.FromHours(6));
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/jobs")).StatusCode);
        host.Clock.Advance(TimeSpan.FromHours(5));
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync("/api/auth/reauthenticate", new { password = TestData.Password }, ApiClient.Json)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/jobs")).StatusCode);
        host.Clock.Advance(TimeSpan.FromHours(2));

        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync("/api/admin/jobs")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task S1_SEC_08_sensitive_admin_operations_need_a_confirmation_from_the_last_10_minutes()
    {
        var (admin, _, _) = await host.EnrolledAdminAsync();
        var export = await (await admin.GetAsync("/api/admin/catalog/export")).Content.ReadAsStringAsync();
        var jobs = await (await admin.GetAsync("/api/admin/jobs?status=deposit_paid")).ReadJsonAsync();
        var jobId = jobs.GetProperty("items")[0].GetProperty("id").GetGuid();
        var version = (await (await admin.GetAsync($"/api/admin/jobs/{jobId}")).ReadJsonAsync()).GetProperty("version").GetUInt32();

        // The login itself counts: within 10 minutes the import goes through.
        Assert.Equal(HttpStatusCode.OK, (await Import()).StatusCode);
        host.Clock.Advance(TimeSpan.FromMinutes(11));

        await ProblemAssert.HasCodeAsync(await Import(), HttpStatusCode.Forbidden, "reauthentication_required");
        await ProblemAssert.HasCodeAsync(await admin.PostAsJsonAsync("/api/admin/demo/reset", new { }, ApiClient.Json), HttpStatusCode.Forbidden, "reauthentication_required");
        await ProblemAssert.HasCodeAsync(await admin.PostAsJsonAsync($"/api/admin/deletion-requests/{Guid.NewGuid()}/execute", new { }, ApiClient.Json),
            HttpStatusCode.Forbidden, "reauthentication_required");
        await ProblemAssert.HasCodeAsync(await admin.PostAsJsonAsync($"/api/admin/payouts/{Guid.NewGuid()}/mark-paid",
            new { paidOn = DateOnly.FromDateTime(DateTime.UtcNow), reference = "TRF-1" }, ApiClient.Json), HttpStatusCode.Forbidden, "reauthentication_required");
        await ProblemAssert.HasCodeAsync(await admin.PostAsJsonAsync($"/api/admin/jobs/{jobId}/cancel", new { reason = "Teste", fullRefund = true, version }, ApiClient.Json),
            HttpStatusCode.Forbidden, "reauthentication_required");
        await ProblemAssert.HasCodeAsync(await admin.PostAsJsonAsync($"/api/admin/jobs/{jobId}/transition", new { to = "cancelled", reason = "Teste", version }, ApiClient.Json),
            HttpStatusCode.Forbidden, "reauthentication_required");
        // Reading stays open.
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/deletion-requests")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync("/api/auth/reauthenticate", new { password = TestData.Password }, ApiClient.Json)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Import()).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await admin.PostAsJsonAsync($"/api/admin/jobs/{jobId}/cancel", new { reason = "Teste", fullRefund = true, version }, ApiClient.Json)).StatusCode);

        host.Clock.Advance(TimeSpan.FromMinutes(11));
        await ProblemAssert.HasCodeAsync(await Import(), HttpStatusCode.Forbidden, "reauthentication_required");

        Task<HttpResponseMessage> Import() =>
            admin.PostAsync("/api/admin/catalog/import", new StringContent(export, System.Text.Encoding.UTF8, "application/json"));
    }
}
