using Shiny.Web.Services;

namespace Shiny.Web.Extensions;

public static class CatalogAdminExtensions
{
    /// <summary>Services de l'administration du catalogue (partie 3, lot A).</summary>
    public static IServiceCollection AddCatalogAdmin(this IServiceCollection services)
    {
        services.AddSingleton<IImageStorageService, ImageStorageService>();
        return services;
    }
}
