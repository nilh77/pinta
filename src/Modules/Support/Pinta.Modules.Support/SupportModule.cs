using FluentValidation;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Pinta.Modules.Support.Data;
using Pinta.Modules.Support.Features;
using Pinta.SharedKernel.Data;

namespace Pinta.Modules.Support;

/// <summary>Support tickets from clients and painters (T1.1, T1.2, A6.1).</summary>
public static class SupportModule
{
    public static IHostApplicationBuilder AddSupportModule(this IHostApplicationBuilder builder)
    {
        builder.Services.AddModuleDbContext<SupportDbContext>(SupportDbContext.Schema);
        builder.Services.AddValidatorsFromAssemblyContaining<CreateTicketRequest>(includeInternalTypes: true);
        return builder;
    }

    public static IEndpointRouteBuilder MapSupportEndpoints(this IEndpointRouteBuilder app)
    {
        TicketEndpoints.Map(app);
        return app;
    }
}
