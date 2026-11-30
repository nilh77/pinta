using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Pinta.Modules.Identity.Domain;
using Pinta.Modules.Identity.Features.Google;

namespace Pinta.Api.IntegrationTests;

public class GoogleLoginTests(PintaApiFactory factory)
{
    [Fact]
    public async Task C4_3_google_is_hidden_without_credentials()
    {
        var client = await ApiClient.CreateAsync(factory);

        var providers = await (await client.GetAsync("/api/auth/providers")).ReadJsonAsync();

        Assert.False(providers.GetProperty("google").GetBoolean());
        await ProblemAssert.HasCodeAsync(await client.GetAsync("/api/auth/google?returnUrl=/pt/cotizar/cuenta"), HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task SEC_02_google_takes_over_an_unconfirmed_account_dropping_its_password_and_sessions()
    {
        // Someone registers the address first, with their own password, and never confirms it.
        var email = TestData.UniqueEmail();
        var squatter = await ApiClient.CreateAsync(factory);
        (await squatter.RegisterAsync(email)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await squatter.GetAsync("/api/auth/me")).StatusCode);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var user = (await users.FindByEmailAsync(email))!;
            var stamp = user.SecurityStamp;
            Assert.True(await GoogleAccountLink.PrepareAsync(users, user));
            // A new stamp ends the squatter's sessions at their next check (at most a minute, IdentityModule).
            Assert.NotEqual(stamp, user.SecurityStamp);
            Assert.False(await users.HasPasswordAsync(user));
            Assert.True(user.EmailConfirmed);
        }

        // The squatter's password no longer works.
        var other = await ApiClient.CreateAsync(factory);
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.LoginAsync(email, TestData.Password)).StatusCode);
    }

    [Fact]
    public async Task SEC_02_google_never_links_to_an_admin_and_keeps_a_confirmed_account_as_it_is()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var admin = (await users.FindByEmailAsync(TestData.AdminEmail))!;
        Assert.False(await GoogleAccountLink.PrepareAsync(users, admin));
        Assert.True(await users.HasPasswordAsync(admin));

        var email = TestData.UniqueEmail();
        var client = await ApiClient.CreateAsync(factory);
        (await client.RegisterAsync(email)).EnsureSuccessStatusCode();
        await TestJobs.ConfirmEmailAsync(factory, client);
        Assert.True(await GoogleAccountLink.PrepareAsync(users, (await users.FindByEmailAsync(email))!));
        Assert.True(await users.HasPasswordAsync((await users.FindByEmailAsync(email))!));
    }

    [Fact]
    public async Task C4_3_with_credentials_the_login_goes_to_google_and_comes_back_under_api()
    {
        await using var configured = factory.WithWebHostBuilder(b => b
            .UseSetting("Authentication:Google:ClientId", "test-client-id")
            .UseSetting("Authentication:Google:ClientSecret", "test-secret"));
        var client = configured.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var providers = await (await client.GetAsync("/api/auth/providers")).ReadJsonAsync();
        var challenge = await client.GetAsync("/api/auth/google?returnUrl=/pt/cotizar/cuenta");

        Assert.True(providers.GetProperty("google").GetBoolean());
        Assert.Equal(HttpStatusCode.Redirect, challenge.StatusCode);
        var location = challenge.Headers.Location!;
        Assert.Equal("accounts.google.com", location.Host);
        Assert.Contains(Uri.EscapeDataString("/api/auth/google/signin"), location.Query);
    }
}
