using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pinta.Modules.Catalog.Data;

namespace Pinta.Api.IntegrationTests;

/// <summary>
/// A1.9: export the price catalog from one environment and import it into another. The import runs on its own database:
/// it overwrites the settings and prices that the other tests rely on.
/// </summary>
public class CatalogTransferTests(PintaApiFactory factory)
{
    [Fact]
    public async Task A1_9_an_exported_catalog_imports_into_another_database_by_key()
    {
        var source = await ApiClient.CreateAdminAsync(factory);
        var export = await source.GetAsync("/api/admin/catalog/export");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        var file = JsonNode.Parse(await export.Content.ReadAsStringAsync())!.AsObject();
        Assert.Equal(1, file["format"]!.GetValue<int>());
        Assert.NotEmpty(file["paints"]!.AsArray());
        Assert.All(file["roomTypes"]!.AsArray(), r => Assert.False(string.IsNullOrEmpty(r!["suggestedPaintKey"]!.GetValue<string>())));
        Assert.Null(file["paints"]![0]!["version"]);

        // The colleague's edits: a new price, a new paint and a room type that suggests it.
        var firstPaint = file["paints"]![0]!.AsObject();
        var firstKey = firstPaint["key"]!.GetValue<string>();
        firstPaint["pricePerLitreCents"] = 1234;
        file["paints"]!.AsArray().Add(new JsonObject
        {
            ["key"] = "imported_paint",
            ["name"] = new JsonObject { ["pt"] = "Tinta importada" },
            ["pricePerLitreCents"] = 999,
            ["coverageM2PerLitre"] = 10m,
            ["coats"] = 2,
            ["isActive"] = true,
        });
        var room = file["roomTypes"]![0]!.DeepClone().AsObject();
        room["key"] = "imported_room";
        room["suggestedPaintKey"] = "imported_paint";
        file["roomTypes"]!.AsArray().Add(room);
        file["settings"]!["siteVisitPriceCents"] = 4321;

        await using var own = new PintaApiFactory();
        await own.InitializeAsync();
        var target = await ApiClient.CreateAdminAsync(own);

        var client = await ApiClient.CreateAsync(own);
        await client.RegisterAsync(TestData.UniqueEmail());
        await ProblemAssert.HasCodeAsync(await client.PostAsJsonAsync("/api/admin/catalog/import", file, ApiClient.Json), HttpStatusCode.Forbidden, "forbidden");
        await ProblemAssert.HasCodeAsync(await client.GetAsync("/api/admin/catalog/export"), HttpStatusCode.Forbidden, "forbidden");

        // Production starts without the demo seed: an empty catalog, not even the settings row.
        await using (var scope = own.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Database.ExecuteSqlRawAsync("""
                DO $$
                DECLARE t record;
                BEGIN
                  FOR t IN SELECT tablename FROM pg_tables WHERE schemaname = 'catalog' AND tablename NOT LIKE '\_\_%' LOOP
                    EXECUTE format('TRUNCATE TABLE catalog.%I CASCADE', t.tablename);
                  END LOOP;
                END $$;
                """);
        }

        var imported = await target.PostAsJsonAsync("/api/admin/catalog/import", file, ApiClient.Json);
        Assert.Equal(HttpStatusCode.OK, imported.StatusCode);
        var result = await imported.ReadJsonAsync();
        var items = new[] { "paints", "surfaceTypes", "roomTypes", "modifiers", "extraItems", "coverageAreas" }.Sum(list => file[list]!.AsArray().Count);
        Assert.Equal((items, 0), (result.GetProperty("created").GetInt32(), result.GetProperty("updated").GetInt32()));

        var paints = (await (await target.GetAsync("/api/admin/catalog/paints")).ReadJsonAsync()).EnumerateArray().ToList();
        Assert.Equal(1234, paints.Single(p => p.GetProperty("key").GetString() == firstKey).GetProperty("pricePerLitreCents").GetInt64());
        var newPaint = paints.Single(p => p.GetProperty("key").GetString() == "imported_paint");
        var rooms = (await (await target.GetAsync("/api/admin/catalog/room-types")).ReadJsonAsync()).EnumerateArray();
        Assert.Equal(newPaint.GetProperty("id").GetString(),
            rooms.Single(r => r.GetProperty("key").GetString() == "imported_room").GetProperty("suggestedPaintId").GetString());
        var settings = await (await target.GetAsync("/api/admin/settings")).ReadJsonAsync();
        Assert.Equal(4321, settings.GetProperty("siteVisitPriceCents").GetInt64());

        // Importing the same file again only updates: nothing is duplicated.
        var again = await (await target.PostAsJsonAsync("/api/admin/catalog/import", file, ApiClient.Json)).ReadJsonAsync();
        Assert.Equal((0, items), (again.GetProperty("created").GetInt32(), again.GetProperty("updated").GetInt32()));

        // A room type whose paint is not in the file nor in the database is rejected, and nothing is saved.
        var broken = file.DeepClone().AsObject();
        broken["roomTypes"]![0]!["suggestedPaintKey"] = "missing_paint";
        broken["paints"]![0]!["pricePerLitreCents"] = 1;
        var rejected = await target.PostAsJsonAsync("/api/admin/catalog/import", broken, ApiClient.Json);
        var problem = await ProblemAssert.HasCodeAsync(rejected, HttpStatusCode.UnprocessableEntity, "validation_failed");
        Assert.True(problem.GetProperty("errors").TryGetProperty("roomTypes[0].suggestedPaintKey", out _));
        var unchanged = (await (await target.GetAsync("/api/admin/catalog/paints")).ReadJsonAsync()).EnumerateArray();
        Assert.Equal(1234, unchanged.Single(p => p.GetProperty("key").GetString() == firstKey).GetProperty("pricePerLitreCents").GetInt64());

        // A malformed file is a per-field 422.
        var invalid = file.DeepClone().AsObject();
        invalid["paints"]![0]!["coats"] = 9;
        invalid["paints"]![0]!["key"] = "Bad Key";
        var invalidProblem = await ProblemAssert.HasCodeAsync(
            await target.PostAsJsonAsync("/api/admin/catalog/import", invalid, ApiClient.Json), HttpStatusCode.UnprocessableEntity, "validation_failed");
        Assert.True(invalidProblem.GetProperty("errors").TryGetProperty("paints[0].coats", out _));
        Assert.True(invalidProblem.GetProperty("errors").TryGetProperty("paints[0].key", out _));
    }
}
