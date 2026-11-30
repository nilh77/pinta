using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Pinta.Modules.Catalog.Contracts;

namespace Pinta.Modules.Catalog.Features.PublicCatalog;

/// <summary>GET /api/company — the legal identity shown in the footer and the legal pages (docs/screens.md).</summary>
internal static class CompanyEndpoint
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/api/company", HandleAsync).WithTags("Catalog").WithName("GetCompany").AllowAnonymous();

    private static async Task<Ok<CompanyDetails>> HandleAsync(ICompanyDetails company, HttpContext http, CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl = "public, max-age=300";
        return TypedResults.Ok(await company.GetAsync(cancellationToken));
    }
}
