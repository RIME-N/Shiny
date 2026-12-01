namespace Shiny.Web.Models;

/// <summary>Les 24 gouvernorats, utilisés comme « région » (profil, livraison, statistiques).</summary>
public static class Governorates
{
    public static readonly IReadOnlyList<string> All =
    [
        "Ariana", "Béja", "Ben Arous", "Bizerte", "Gabès", "Gafsa", "Jendouba", "Kairouan",
        "Kasserine", "Kébili", "Le Kef", "Mahdia", "La Manouba", "Médenine", "Monastir", "Nabeul",
        "Sfax", "Sidi Bouzid", "Siliana", "Sousse", "Tataouine", "Tozeur", "Tunis", "Zaghouan"
    ];
}
