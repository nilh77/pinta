using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Pinta.Modules.Identity.Contracts;
using Pinta.Modules.Notifications.Contracts;

namespace Pinta.Api.IntegrationTests;

/// <summary>
/// Production (docs/architecture.md, «Entornos»; docs/deploy-production.md): migrations and the base catalog, the
/// partners' accounts from configuration, no demo data and no reset. Own database and storage.
/// </summary>
public class ProductionEnvironmentTests
{
    [Fact]
    public async Task Production_starts_with_the_catalog_and_the_partners_only_who_set_their_password_by_email()
    {
        const string partner = "socio@olapinta.test";
        await using var production = new PintaApiFactory
        {
            EnvironmentName = "Production",
            Settings = new Dictionary<string, string>
            {
                ["Bootstrap:Admins:0:Name"] = "Socio Um",
                ["Bootstrap:Admins:0:Email"] = partner,
            },
        };
        await production.InitializeAsync();
        // Secure cookies only travel over HTTPS, as from the browser to Railway.
        var client = production.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });
        await client.RefreshAntiforgeryAsync();

        // The site works from the first start: catalog and company data, but no demo accounts or jobs.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/catalog")).StatusCode);
        var company = await (await client.GetAsync("/api/company")).ReadJsonAsync();
        Assert.False(string.IsNullOrEmpty(company.GetProperty("name").GetString()));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync(TestData.AdminEmail, TestData.DemoPassword)).StatusCode);

        // The partner has no password until they set one through «¿Olvidaste tu contraseña?».
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync(partner, TestData.DemoPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = partner }, ApiClient.Json)).StatusCode);
        var link = new Uri(Assert.Single(production.Emails.To<ResetPasswordEmail>(partner)).ResetUrl);
        var query = QueryHelpers.ParseQuery(link.Query);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/auth/reset-password",
            new { userId = query["userId"].ToString(), token = query["token"].ToString(), password = "socio-password-123" }, ApiClient.Json)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync(partner, "socio-password-123")).StatusCode);

        // SEC-08: the admin area stays shut until the partner turns on two-step verification, whatever the configuration says.
        Assert.True(production.Services.GetRequiredService<IAdminAccess>().TwoFactorRequired);
        await ProblemAssert.HasCodeAsync(await client.GetAsync("/api/admin/settings"), HttpStatusCode.Forbidden, "two_factor_setup_required");
        await TwoFactor.EnrolAsync(client);

        // A partner: the admin area opens, there are no jobs and the demo reset does not exist.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/admin/settings")).StatusCode);
        Assert.Equal(0, (await (await client.GetAsync("/api/admin/jobs")).ReadJsonAsync()).GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/api/admin/demo/reset", new { }, ApiClient.Json)).StatusCode);
    }
}
