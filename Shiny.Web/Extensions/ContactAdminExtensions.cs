using Shiny.Web.Services.Contact;

namespace Shiny.Web.Extensions;

public static class ContactAdminExtensions
{
    /// <summary>Boîte de réception des messages de contact (partie 9, lot A).</summary>
    public static IServiceCollection AddShinyContactAdmin(this IServiceCollection services)
    {
        services.AddScoped<IContactAdminService, ContactAdminService>();
        return services;
    }
}
