using Shiny.Web.Services.Customers;

namespace Shiny.Web.Extensions;

public static class CustomersExtensions
{
    /// <summary>Gestion des clients par l'administration (partie 8, lot B).</summary>
    public static IServiceCollection AddShinyCustomers(this IServiceCollection services)
    {
        services.AddScoped<ICustomerAdminService, CustomerAdminService>();
        return services;
    }
}
