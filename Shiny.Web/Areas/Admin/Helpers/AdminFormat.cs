using System.Globalization;

namespace Shiny.Web.Areas.Admin.Helpers;

/// <summary>Formats d'affichage de l'administration (indépendants de la culture du serveur).</summary>
public static class AdminFormat
{
    /// <summary>12.5 devient « 12,500 DT » (dinar tunisien, 3 décimales).</summary>
    public static string Price(decimal value) =>
        value.ToString("0.000", CultureInfo.InvariantCulture).Replace('.', ',') + " DT";

    public static string Date(DateTime utc) =>
        utc.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
}
