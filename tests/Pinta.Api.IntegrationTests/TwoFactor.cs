using System.Buffers.Binary;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Pinta.Modules.Identity.Contracts;
using Pinta.Modules.Identity.Domain;

namespace Pinta.Api.IntegrationTests;

/// <summary>An authenticator app (RFC 6238: SHA-1, 30 s, 6 digits) and admins of their own for the SEC-08 tests.</summary>
public static class TwoFactor
{
    public static string Code(string sharedKey, DateTimeOffset? at = null)
    {
        var key = Base32(sharedKey.Replace(" ", "", StringComparison.Ordinal).ToUpperInvariant());
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, (at ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds() / 30);
        var hash = HMACSHA1.HashData(key, counter);
        var offset = hash[^1] & 0x0f;
        var binary = BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(offset)) & 0x7fffffff;
        return (binary % 1_000_000).ToString("D6");
    }

    /// <summary>A new admin with a password (the demo admins are shared by every other test).</summary>
    public static async Task<string> CreateAdminAsync(PintaApiFactory factory)
    {
        var email = $"admin-{Guid.NewGuid():N}@example.test";
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var admin = new User { UserName = email, Email = email, EmailConfirmed = true, Name = "Socio Teste" };
        (await users.CreateAsync(admin, TestData.Password)).EnsureSucceeded();
        (await users.AddToRoleAsync(admin, RoleNames.Admin)).EnsureSucceeded();
        return email;
    }

    /// <summary>Setup and enable through the API; returns the key and the recovery codes shown once.</summary>
    public static async Task<(string Key, string[] RecoveryCodes)> EnrolAsync(HttpClient client)
    {
        var setup = await client.PostAsync("/api/auth/2fa/setup", null);
        setup.EnsureSuccessStatusCode();
        var key = (await setup.ReadJsonAsync()).GetProperty("sharedKey").GetString()!;
        var enabled = await client.PostAsJsonAsync("/api/auth/2fa/enable", new { code = Code(key) }, ApiClient.Json);
        enabled.EnsureSuccessStatusCode();
        var codes = (await enabled.ReadJsonAsync()).GetProperty("codes").EnumerateArray().Select(c => c.GetString()!).ToArray();
        return (key, codes);
    }

    private static void EnsureSucceeded(this IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(JsonSerializer.Serialize(result.Errors));
        }
    }

    private static byte[] Base32(string text)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bytes = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var c in text.TrimEnd('='))
        {
            buffer = (buffer << 5) | alphabet.IndexOf(c, StringComparison.Ordinal);
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                bytes.Add((byte)(buffer >> bits));
                buffer &= (1 << bits) - 1;
            }
        }

        return [.. bytes];
    }
}
