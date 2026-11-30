using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Pinta.Modules.Notifications.Contracts;
using Pinta.Modules.Notifications.Domain;
using Pinta.Modules.Notifications.Features.Push;
using Pinta.Modules.Payments.Stripe;
using Testcontainers.Minio;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(Pinta.Api.IntegrationTests.PintaApiFactory))]

namespace Pinta.Api.IntegrationTests;

/// <summary>
/// The real API on a real PostgreSQL (Testcontainers), in Development so migrations and the demo seed run, or in another
/// environment for the tests that check what changes there (the Demo environment on Railway).
/// </summary>
public sealed class PintaApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    // Same image as the AppHost: MinIO no longer publishes images on Docker Hub.
    private readonly MinioContainer _minio = new MinioBuilder("cgr.dev/chainguard/minio:latest").Build();

    public string EnvironmentName { get; init; } = "Development";

    /// <summary>Extra configuration for one test's own host (e.g. <c>Bootstrap:Admins:0:Email</c> in Production).</summary>
    public IReadOnlyDictionary<string, string> Settings { get; init; } = new Dictionary<string, string>();

    public InMemoryEmailQueue Emails { get; } = new();

    public FakeStripe Stripe { get; } = new();

    public FakePushTransport Push { get; } = new();

    /// <summary>A clock the test moves (SecurityTests); the system clock otherwise.</summary>
    public TimeProvider? Clock { get; init; }

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _minio.StartAsync());
        // Build the host once, before tests run in parallel: the lazy first CreateClient is not thread-safe and two
        // hosts would migrate and seed the same database at the same time.
        _ = Server;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);
        // appsettings.Development.json is read only in Development; on Railway it is the Seed__DemoPassword variable.
        builder.UseSetting("Seed:DemoPassword", TestData.DemoPassword);
        builder.UseSetting("ConnectionStrings:pinta", _postgres.GetConnectionString());
        builder.UseSetting("ConnectionStrings:minio", $"Endpoint={_minio.GetConnectionString()};AccessKey={_minio.GetAccessKey()};SecretKey={_minio.GetSecretKey()}");
        builder.UseSetting("RateLimits:AuthPerMinute", "1000");
        builder.UseSetting("RateLimits:EstimatePerMinute", "1000");
        builder.UseSetting("RateLimits:UploadsPerMinute", "1000");
        builder.UseSetting("Web:BaseUrl", "http://web.test");
        builder.UseSetting("Stripe:WebhookSecret", FakeStripe.WebhookSecret);
        // Push on, with a transport that records instead of calling the push services.
        builder.UseSetting("Push:PublicKey", "test-public-key");
        builder.UseSetting("Push:PrivateKey", "test-private-key");
        // The demo admins are shared by every test: they work without two-step verification here. SecurityTests turn it
        // back on with a host of their own, and Production ignores this setting.
        builder.UseSetting("Identity:AdminTwoFactorRequired", "false");
        foreach (var (key, value) in Settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IEmailQueue>(Emails);
            services.AddSingleton<IStripeGateway>(Stripe);
            services.AddSingleton<IPushTransport>(Push);
            if (Clock is not null)
            {
                services.AddSingleton(Clock);
            }
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        await _minio.DisposeAsync();
    }
}

/// <summary>A clock that stands still until the test moves it; it starts at the real time so TOTP codes match.</summary>
public sealed class TestClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;

    public override DateTimeOffset GetUtcNow() => Now;

    public void Advance(TimeSpan by) => Now += by;
}

/// <summary>Captures queued emails instead of sending them through Hangfire and Mailpit.</summary>
public sealed class InMemoryEmailQueue : IEmailQueue
{
    private readonly ConcurrentQueue<Email> _emails = new();

    public Task EnqueueAsync(Email email, CancellationToken cancellationToken = default)
    {
        _emails.Enqueue(email);
        return Task.CompletedTask;
    }

    public IReadOnlyList<T> To<T>(string address) where T : Email =>
        _emails.OfType<T>().Where(e => e.To == address).ToList();
}

/// <summary>Records web push messages; endpoints listed in <see cref="Gone"/> answer as expired subscriptions.</summary>
public sealed class FakePushTransport : IPushTransport
{
    private readonly ConcurrentQueue<(string Endpoint, string Payload)> _sent = new();

    public ConcurrentDictionary<string, bool> Gone { get; } = new();

    public Task<PushOutcome> SendAsync(PushSubscription subscription, string payload, CancellationToken cancellationToken)
    {
        if (Gone.ContainsKey(subscription.Endpoint))
        {
            return Task.FromResult(PushOutcome.Gone);
        }

        _sent.Enqueue((subscription.Endpoint, payload));
        return Task.FromResult(PushOutcome.Delivered);
    }

    public IReadOnlyList<string> To(string endpoint) => [.. _sent.Where(s => s.Endpoint == endpoint).Select(s => s.Payload)];
}
