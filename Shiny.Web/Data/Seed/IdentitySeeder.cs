using Microsoft.AspNetCore.Identity;
using Shiny.Web.Models;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Seed;

/// <summary>Crée les rôles et le premier administrateur. Peut être exécuté à chaque démarrage.</summary>
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole(role)), logger);
            }
        }

        var email = configuration["AdminAccount:Email"]?.Trim();
        var password = configuration["AdminAccount:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "Compte administrateur non créé : ajoutez AdminAccount:Email et AdminAccount:Password dans les secrets utilisateur.");
            return;
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            // On ne donne jamais le rôle Admin à un compte déjà inscrit :
            // n'importe qui aurait pu s'inscrire avec cette adresse.
            if (!await userManager.IsInRoleAsync(existing, Roles.Admin))
            {
                logger.LogWarning(
                    "L'adresse administrateur est déjà utilisée par un compte non administrateur. Choisissez une autre adresse.");
            }

            return;
        }

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = "Admin",
            LastName = "SHINY"
        };

        var created = await userManager.CreateAsync(admin, password);
        if (!created.Succeeded)
        {
            EnsureSucceeded(created, logger);
            return;
        }

        var added = await userManager.AddToRoleAsync(admin, Roles.Admin);
        if (!added.Succeeded)
        {
            // Évite de laisser un compte administrateur sans rôle.
            await userManager.DeleteAsync(admin);
            EnsureSucceeded(added, logger);
            return;
        }

        logger.LogInformation("Compte administrateur initial créé.");
    }

    private static void EnsureSucceeded(IdentityResult result, ILogger logger)
    {
        if (!result.Succeeded)
        {
            logger.LogError("Initialisation Identity : {Errors}",
                string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
