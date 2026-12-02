namespace Shiny.Web.Models;

/// <summary>
/// Informations de la boutique, lues dans la section "Shop" de appsettings.json.
/// Une valeur vide s'affiche « [à compléter] » : un seul endroit à remplir pour tout le site.
/// </summary>
public class ShopOptions
{
    public const string SectionName = "Shop";
    public const string Placeholder = "[à compléter]";

    public string Name { get; set; } = "SHINY";
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Instagram { get; set; }
    public string? Facebook { get; set; }

    /// <summary>Frais de livraison fixes en dinars (proposition de l'équipe : 7,000 DT).</summary>
    public decimal DeliveryFee { get; set; } = 7.000m;

    public static string OrPlaceholder(string? value)
        => string.IsNullOrWhiteSpace(value) ? Placeholder : value.Trim();

    /// <summary>Un lien de réseau social n'est affiché que s'il est http(s) : jamais de javascript:.</summary>
    public static string? SafeUrl(string? value)
        => Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri)
           && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            ? uri.ToString()
            : null;
}
