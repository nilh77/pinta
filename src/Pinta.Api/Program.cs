using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Pinta.Api.Infrastructure;
using Pinta.Api.Seed;
using Pinta.Modules.Catalog;
using Pinta.Modules.Finance;
using Pinta.Modules.Support;
using Pinta.Modules.Identity;
using Pinta.Modules.Identity.Data;
using Pinta.Modules.Jobs;
using Pinta.Modules.Media;
using Pinta.Modules.Notifications;
using Pinta.Modules.Painters;
using Pinta.Modules.Payments;
using Pinta.Modules.Quoting;
using Pinta.SharedKernel.Events;
using Pinta.SharedKernel.Idempotency;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
// writeToProviders keeps the OpenTelemetry logger from ServiceDefaults, so logs reach the Aspire dashboard.
builder.Services.AddSerilog(
    (services, logger) => logger
        .ReadFrom.Configuration(builder.Configuration)
        .Enrich.FromLogContext()
        .WriteTo.Console(outputTemplate:
            "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj} {TraceId}{NewLine}{Exception}"),
    writeToProviders: true);

builder.AddNpgsqlDataSource("pinta");
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemDetailsSetup.Customize);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
    // Numbers travel as JSON numbers only (amounts in cents, measures in metres), so the OpenAPI types are plain numbers.
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});
builder.Services.AddPintaOpenApi();
builder.Services.AddRequestLocalization(options =>
{
    string[] cultures = ["pt", "es", "en"];
    options.SetDefaultCulture(cultures[0]).AddSupportedCultures(cultures).AddSupportedUICultures(cultures);
    options.ApplyCurrentCultureToResponseHeaders = true;
});
builder.AddAntiforgeryHeader();
builder.AddRateLimits();
builder.Services.AddIntegrationEvents();
builder.Services.AddIdempotency();
builder.AddHangfireJobs();

builder.AddIdentityModule();
builder.AddCatalogModule();
builder.AddQuotingModule();
builder.AddJobsModule();
builder.AddPaintersModule();
builder.AddPaymentsModule();
builder.AddMediaModule();
builder.AddNotificationsModule();
builder.AddFinanceModule();
builder.AddSupportModule();

// Keys in PostgreSQL so sessions survive restarts (docs/integrations.md); not while the OpenAPI document is generated on build.
var dataProtection = builder.Services.AddDataProtection().SetApplicationName("Pinta");
if (!OpenApiGeneration.IsRunning)
{
    dataProtection.PersistKeysToDbContext<IdentityModuleDbContext>();
}

// Only the web app reaches the API (Railway private network, docs/deploy-railway.md); it passes on the edge's
// X-Forwarded-Proto, so the Secure cookies and antiforgery outside Development see the request as HTTPS.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    // SEC-06: one hop (the web app) and, when ForwardedHeaders:KnownNetworks lists them (CIDRs separated by commas, e.g.
    // Railway's private network), only from those addresses. Unset, any source is trusted, as the API is not public.
    options.ForwardLimit = 1;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    foreach (var cidr in (builder.Configuration["ForwardedHeaders:KnownNetworks"] ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(cidr));
    }
});

var app = builder.Build();

app.UseForwardedHeaders();
// First after the proxy headers, so error responses written on the way out still see the request language.
app.UseRequestLocalization();
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // A body or parameter that cannot be bound (malformed JSON, unknown enum value) is the client's fault: 400 bad_request, not 500.
    StatusCodeSelector = exception => exception is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status500InternalServerError,
    SuppressDiagnosticsCallback = context => context.Exception is BadHttpRequestException,
});
app.UseStatusCodePages();
app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseMiddleware<AntiforgeryValidationMiddleware>();

app.MapDefaultEndpoints();
app.MapOpenApi();
app.MapHangfireAdminDashboard();

app.MapIdentityEndpoints();
app.MapCatalogEndpoints();
app.MapQuotingEndpoints();
app.MapJobsEndpoints();
app.MapPaintersEndpoints();
app.MapPaymentsEndpoints();
app.MapMediaEndpoints();
app.MapNotificationsEndpoints();
app.MapFinanceEndpoints();
app.MapSupportEndpoints();
DemoReset.Map(app);

// Every environment migrates at startup (one API instance); only Development and Demo get demo data
// (docs/architecture.md, «Entornos»). The build-time OpenAPI generator runs this without a database and skips it.
if (!OpenApiGeneration.IsRunning)
{
    await app.Services.MigrateModulesAsync();
    if (app.Environment.HasDemoData())
    {
        await DemoSeeder.SeedAsync(app.Services);
    }
    else
    {
        await ProductionBootstrap.RunAsync(app.Services);
    }
}

app.Services.ScheduleRecurringJobs();

app.Run();

public partial class Program;
