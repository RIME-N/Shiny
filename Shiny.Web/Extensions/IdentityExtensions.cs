using Microsoft.AspNetCore.Identity;
using Shiny.Web.Data;
using Shiny.Web.Data.Seed;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services;

namespace Shiny.Web.Extensions;

/// <summary>Configuration de l'authentification, regroupée pour garder Program.cs court.</summary>
public static class IdentityExtensions
{
    public static IServiceCollection AddShinyIdentity(this IServiceCollection services)
    {
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                // Politique de mot de passe
                options.Password.RequiredLength = 8;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = true;

                // Blocage temporaire après plusieurs échecs
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);

                options.User.RequireUniqueEmail = true;
                // Le nom d'utilisateur est l'e-mail, déjà validé : pas de liste de caractères.
                options.User.AllowedUserNameCharacters = string.Empty;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager<ShinySignInManager>()
            .AddClaimsPrincipalFactory<ShinyClaimsPrincipalFactory>()
            .AddErrorDescriber<FrenchIdentityErrorDescriber>()
            .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.LogoutPath = "/Account/Logout";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.ExpireTimeSpan = TimeSpan.FromDays(14);
            options.SlidingExpiration = true;
        });

        services.AddScoped<IAccountService, AccountService>();

        return services;
    }

    public static async Task SeedIdentityAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");

        try
        {
            await IdentitySeeder.SeedAsync(scope.ServiceProvider, app.Configuration, logger);
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Rôles et administrateur non initialisés. La migration AddIdentity est-elle appliquée (Update-Database) ?");
        }
    }
}
