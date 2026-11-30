using Microsoft.AspNetCore.Identity;
using Pinta.Modules.Catalog.Data;
using Pinta.Modules.Identity.Contracts;
using Pinta.Modules.Identity.Domain;
using Pinta.SharedKernel;

namespace Pinta.Api.Seed;

/// <summary>One partner account to create in Production (<c>Bootstrap:Admins:{n}:Name</c> and <c>:Email</c>).</summary>
public sealed class BootstrapAdmin
{
    public string Name { get; set; } = "";

    public string Email { get; set; } = "";
}

/// <summary>
/// What an empty Production database needs to open (docs/architecture.md, «Entornos»): the base catalog, replaced later
/// with «Importar catálogo» (A1.9), and the partners' admin accounts. Never demo data. Accounts are created without a
/// password: each partner sets it with «¿Olvidaste tu contraseña?», so no password travels through configuration.
/// </summary>
public static class ProductionBootstrap
{
    public static async Task RunAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
        await CatalogSeeder.SeedAsync(scope.ServiceProvider.GetRequiredService<CatalogDbContext>(), now);

        var admins = scope.ServiceProvider.GetRequiredService<IConfiguration>().GetSection("Bootstrap:Admins").Get<BootstrapAdmin[]>() ?? [];
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(ProductionBootstrap));
        foreach (var admin in admins.Where(a => !string.IsNullOrWhiteSpace(a.Email)))
        {
            var email = admin.Email.Trim();
            if (await users.FindByEmailAsync(email) is not null)
            {
                continue;
            }

            var user = new User
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                Name = string.IsNullOrWhiteSpace(admin.Name) ? email : admin.Name.Trim(),
                Locale = Locale.Pt,
                CreatedAt = now,
                TermsAcceptedAt = now,
            };
            Ensure(await users.CreateAsync(user));
            Ensure(await users.AddToRoleAsync(user, RoleNames.Admin));
            // No personal data in logs: only that an account was created.
            logger.LogInformation("Bootstrap created an admin account");
        }
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }
}
