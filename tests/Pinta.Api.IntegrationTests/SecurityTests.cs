using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.WebUtilities;
using Pinta.Modules.Notifications.Contracts;

namespace Pinta.Api.IntegrationTests;

/// <summary>SEC-08 on the shared host: two-step verification, re-authentication and the email change (S1, C5.8).</summary>
public class SecurityTests(PintaApiFactory factory)
{
    [Fact]
    public async Task S1_SEC_08_an_admin_enrols_two_step_verification_and_the_login_then_asks_for_the_code()
    {
        var email = await TwoFactor.CreateAdminAsync(factory);
        var client = await ApiClient.CreateAsync(factory);
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync(email, TestData.Password)).StatusCode);
        var before = await (await client.GetAsync("/api/auth/2fa")).ReadJsonAsync();
        Assert.False(before.GetProperty("enabled").GetBoolean());
        Assert.False((await (await client.GetAsync("/api/auth/me")).ReadJsonAsync()).GetProperty("twoFactorEnabled").GetBoolean());

        var setup = await (await client.PostAsync("/api/auth/2fa/setup", null)).ReadJsonAsync();
        Assert.StartsWith("otpauth://totp/Pinta:", setup.GetProperty("authenticatorUri").GetString());
        Assert.Contains("<svg", setup.GetProperty("qrCodeSvg").GetString());
        var key = setup.GetProperty("sharedKey").GetString()!;
        var wrong = await client.PostAsJsonAsync("/api/auth/2fa/enable", new { code = "000000" == TwoFactor.Code(key) ? "111111" : "000000" }, ApiClient.Json);
        var enabled = await client.PostAsJsonAsync("/api/auth/2fa/enable", new { code = TwoFactor.Code(key) }, ApiClient.Json);
        var again = await client.PostAsync("/api/auth/2fa/setup", null);

        await ProblemAssert.HasCodeAsync(wrong, HttpStatusCode.UnprocessableEntity, "validation_failed");
        Assert.Equal(10, (await enabled.ReadJsonAsync()).GetProperty("codes").GetArrayLength());
        await ProblemAssert.HasCodeAsync(again, HttpStatusCode.Conflict, "invalid_transition");
        Assert.True((await (await client.GetAsync("/api/auth/me")).ReadJsonAsync()).GetProperty("twoFactorEnabled").GetBoolean());

        // From now on the password alone opens no session.
        var other = await ApiClient.CreateAsync(factory);
        await ProblemAssert.HasCodeAsync(await other.LoginAsync(email, TestData.Password), HttpStatusCode.Unauthorized, "two_factor_required");
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync("/api/auth/me")).StatusCode);
        await ProblemAssert.HasCodeAsync(await other.PostAsJsonAsync("/api/auth/login/2fa", new { code = "12345" }, ApiClient.Json),
            HttpStatusCode.Unauthorized, "invalid_two_factor_code");
        var signedIn = await other.PostAsJsonAsync("/api/auth/login/2fa", new { code = TwoFactor.Code(key) }, ApiClient.Json);
        Assert.Equal(HttpStatusCode.OK, signedIn.StatusCode);
        Assert.Equal("admin", (await signedIn.ReadJsonAsync()).GetProperty("role").GetString());
        await other.RefreshAntiforgeryAsync();
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync("/api/admin/jobs")).StatusCode);
    }

    [Fact]
    public async Task S1_SEC_08_a_recovery_code_signs_in_once_and_new_codes_replace_the_old()
    {
        var email = await TwoFactor.CreateAdminAsync(factory);
        var admin = await ApiClient.CreateAsync(factory);
        await admin.LoginAsync(email, TestData.Password);
        var (_, codes) = await TwoFactor.EnrolAsync(admin);

        var first = await ApiClient.CreateAsync(factory);
        await first.LoginAsync(email, TestData.Password);
        Assert.Equal(HttpStatusCode.OK, (await first.PostAsJsonAsync("/api/auth/login/2fa", new { code = codes[0].ToLowerInvariant() }, ApiClient.Json)).StatusCode);
        var second = await ApiClient.CreateAsync(factory);
        await second.LoginAsync(email, TestData.Password);
        await ProblemAssert.HasCodeAsync(await second.PostAsJsonAsync("/api/auth/login/2fa", new { code = codes[0] }, ApiClient.Json),
            HttpStatusCode.Unauthorized, "invalid_two_factor_code");
        Assert.Equal(9, (await (await admin.GetAsync("/api/auth/2fa")).ReadJsonAsync()).GetProperty("recoveryCodesLeft").GetInt32());

        var renewed = await (await admin.PostAsync("/api/auth/2fa/recovery-codes", null)).ReadJsonAsync();
        Assert.Equal(10, renewed.GetProperty("codes").GetArrayLength());
        await ProblemAssert.HasCodeAsync(await second.PostAsJsonAsync("/api/auth/login/2fa", new { code = codes[1] }, ApiClient.Json),
            HttpStatusCode.Unauthorized, "invalid_two_factor_code");
        Assert.Equal(HttpStatusCode.OK, (await second.PostAsJsonAsync("/api/auth/login/2fa",
            new { code = renewed.GetProperty("codes")[0].GetString() }, ApiClient.Json)).StatusCode);
    }

    [Fact]
    public async Task S1_SEC_08_the_second_step_needs_the_password_first_and_wrong_codes_lock_the_account()
    {
        var email = await TwoFactor.CreateAdminAsync(factory);
        var admin = await ApiClient.CreateAsync(factory);
        await admin.LoginAsync(email, TestData.Password);
        var (key, _) = await TwoFactor.EnrolAsync(admin);

        var stranger = await ApiClient.CreateAsync(factory);
        await ProblemAssert.HasCodeAsync(await stranger.PostAsJsonAsync("/api/auth/login/2fa", new { code = TwoFactor.Code(key) }, ApiClient.Json),
            HttpStatusCode.Unauthorized, "unauthenticated");

        await stranger.LoginAsync(email, TestData.Password);
        var wrongCode = TwoFactor.Code(key) == "000000" ? "111111" : "000000";
        for (var i = 0; i < 5; i++)
        {
            await stranger.PostAsJsonAsync("/api/auth/login/2fa", new { code = wrongCode }, ApiClient.Json);
        }

        await ProblemAssert.HasCodeAsync(await stranger.PostAsJsonAsync("/api/auth/login/2fa", new { code = TwoFactor.Code(key) }, ApiClient.Json),
            HttpStatusCode.Unauthorized, "invalid_two_factor_code");
    }

    [Fact]
    public async Task SEC_08_two_step_setup_is_for_admins_and_reauthentication_takes_the_password_or_a_code()
    {
        var client = await ApiClient.CreateAsync(factory);
        await client.RegisterAsync(TestData.UniqueEmail());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync("/api/auth/2fa/setup", null)).StatusCode);
        await ProblemAssert.HasCodeAsync(await client.PostAsJsonAsync("/api/auth/reauthenticate", new { password = "not-the-password" }, ApiClient.Json),
            HttpStatusCode.UnprocessableEntity, "validation_failed");
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/auth/reauthenticate", new { password = TestData.Password }, ApiClient.Json)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);

        var email = await TwoFactor.CreateAdminAsync(factory);
        var admin = await ApiClient.CreateAsync(factory);
        await admin.LoginAsync(email, TestData.Password);
        var (key, codes) = await TwoFactor.EnrolAsync(admin);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync("/api/auth/reauthenticate", new { code = TwoFactor.Code(key) }, ApiClient.Json)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync("/api/auth/reauthenticate", new { code = codes[2] }, ApiClient.Json)).StatusCode);
        await ProblemAssert.HasCodeAsync(await admin.PostAsJsonAsync("/api/auth/reauthenticate", new { code = codes[2] }, ApiClient.Json),
            HttpStatusCode.UnprocessableEntity, "validation_failed");
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/jobs")).StatusCode);
    }

    [Fact]
    public async Task S1_SEC_08_resetting_the_password_never_opens_a_session()
    {
        var email = await TwoFactor.CreateAdminAsync(factory);
        var client = await ApiClient.CreateAsync(factory);
        await client.PostAsJsonAsync("/api/auth/forgot-password", new { email }, ApiClient.Json);
        var query = QueryHelpers.ParseQuery(new Uri(Assert.Single(factory.Emails.To<ResetPasswordEmail>(email)).ResetUrl).Query);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/auth/reset-password",
            new { userId = query["userId"].ToString(), token = query["token"].ToString(), password = "a-new-long-password" }, ApiClient.Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task C5_8_SEC_08_a_new_email_replaces_the_current_one_only_from_its_link()
    {
        var oldEmail = TestData.UniqueEmail();
        var client = await ApiClient.CreateAsync(factory);
        await client.RegisterAsync(oldEmail);
        var newEmail = TestData.UniqueEmail();

        var asked = await client.PutAsJsonAsync("/api/me", Profile(newEmail, TestData.Password), ApiClient.Json);
        var nameOnly = await client.PutAsJsonAsync("/api/me", Profile(newEmail, null, "Ana Maria Costa"), ApiClient.Json);

        Assert.Equal(HttpStatusCode.OK, asked.StatusCode);
        var profile = await nameOnly.ReadJsonAsync();
        Assert.Equal((oldEmail, newEmail, "Ana Maria Costa"),
            (profile.GetProperty("email").GetString(), profile.GetProperty("newEmail").GetString(), profile.GetProperty("name").GetString()));
        var notice = Assert.Single(factory.Emails.To<EmailChangeRequestedEmail>(oldEmail));
        Assert.Equal(newEmail, notice.NewEmail);
        var link = new Uri(Assert.Single(factory.Emails.To<EmailChangeEmail>(newEmail)).ConfirmationUrl);
        Assert.Equal("http://web.test/pt/confirmar-cambio-email", link.GetLeftPart(UriPartial.Path));
        Assert.DoesNotContain("@", Uri.UnescapeDataString(link.Query));

        // Until the link is opened the current email is the account's.
        var other = await ApiClient.CreateAsync(factory);
        Assert.Equal(HttpStatusCode.OK, (await other.LoginAsync(oldEmail, TestData.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await (await ApiClient.CreateAsync(factory)).LoginAsync(newEmail, TestData.Password)).StatusCode);

        var query = QueryHelpers.ParseQuery(link.Query);
        var anonymous = await ApiClient.CreateAsync(factory);
        var confirmed = await anonymous.PostAsJsonAsync("/api/auth/confirm-email-change",
            new { userId = query["userId"].ToString(), token = query["token"].ToString() }, ApiClient.Json);
        var twice = await anonymous.PostAsJsonAsync("/api/auth/confirm-email-change",
            new { userId = query["userId"].ToString(), token = query["token"].ToString() }, ApiClient.Json);

        Assert.Equal(HttpStatusCode.NoContent, confirmed.StatusCode);
        await ProblemAssert.HasCodeAsync(twice, HttpStatusCode.UnprocessableEntity, "validation_failed");
        Assert.Equal(HttpStatusCode.OK, (await (await ApiClient.CreateAsync(factory)).LoginAsync(newEmail, TestData.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await (await ApiClient.CreateAsync(factory)).LoginAsync(oldEmail, TestData.Password)).StatusCode);
        var me = await (await client.GetAsync("/api/me")).ReadJsonAsync();
        Assert.Equal((newEmail, true), (me.GetProperty("email").GetString(), me.GetProperty("emailConfirmed").GetBoolean()));
        Assert.Equal(System.Text.Json.JsonValueKind.Null, me.GetProperty("newEmail").ValueKind);
    }

    [Fact]
    public async Task C5_8_SEC_08_a_pending_email_change_is_cancelled_by_the_current_email_and_voided_by_a_password_change()
    {
        var client = await ApiClient.CreateAsync(factory);
        var email = TestData.UniqueEmail();
        await client.RegisterAsync(email);
        var first = TestData.UniqueEmail();
        var second = TestData.UniqueEmail();

        await client.PutAsJsonAsync("/api/me", Profile(first, TestData.Password), ApiClient.Json);
        var cancelled = await (await client.PutAsJsonAsync("/api/me", Profile(email, null), ApiClient.Json)).ReadJsonAsync();
        Assert.Equal(System.Text.Json.JsonValueKind.Null, cancelled.GetProperty("newEmail").ValueKind);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await Confirm(first)).StatusCode);

        await client.PutAsJsonAsync("/api/me", Profile(second, TestData.Password), ApiClient.Json);
        await client.PostAsJsonAsync("/api/me/password", new { currentPassword = TestData.Password, newPassword = "another-long-password" }, ApiClient.Json);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await Confirm(second)).StatusCode);
        Assert.Equal(email, (await (await client.GetAsync("/api/me")).ReadJsonAsync()).GetProperty("email").GetString());

        // A taken address is refused when the link is opened, too.
        var third = TestData.UniqueEmail();
        await client.PutAsJsonAsync("/api/me", Profile(third, "another-long-password"), ApiClient.Json);
        await (await ApiClient.CreateAsync(factory)).RegisterAsync(third);
        await ProblemAssert.HasCodeAsync(await Confirm(third), HttpStatusCode.Conflict, "email_taken");

        async Task<HttpResponseMessage> Confirm(string to)
        {
            var query = QueryHelpers.ParseQuery(new Uri(factory.Emails.To<EmailChangeEmail>(to).Last().ConfirmationUrl).Query);
            return await (await ApiClient.CreateAsync(factory)).PostAsJsonAsync("/api/auth/confirm-email-change",
                new { userId = query["userId"].ToString(), token = query["token"].ToString() }, ApiClient.Json);
        }
    }

    private static object Profile(string email, string? currentPassword, string name = "Ana Costa") =>
        new { name, email, phone = "+351912345678", locale = "pt", taxId = (string?)null, companyName = (string?)null, marketingConsent = false, currentPassword };
}
