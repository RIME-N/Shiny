using System.Globalization;

namespace Shiny.Web.Models;

/// <summary>Affichage des montants en dinars tunisiens : « 1 234,500 DT ». Indépendant de la culture du serveur.</summary>
public static class Money
{
    public static string Format(decimal value)
    {
        var rounded = decimal.Round(value, 3, MidpointRounding.AwayFromZero);
        var text = Math.Abs(rounded).ToString("0.000", CultureInfo.InvariantCulture);
        var dot = text.IndexOf('.');
        var integerPart = text[..dot];
        var decimals = text[(dot + 1)..];

        var grouped = new System.Text.StringBuilder();
        for (var i = 0; i < integerPart.Length; i++)
        {
            if (i > 0 && (integerPart.Length - i) % 3 == 0)
            {
                grouped.Append(' ');
            }
            grouped.Append(integerPart[i]);
        }

        var sign = rounded < 0 ? "-" : string.Empty;
        return $"{sign}{grouped},{decimals} DT";
    }

    /// <summary>Valeur pour un attribut HTML (point décimal, sans espace) : lue par le JavaScript.</summary>
    public static string Raw(decimal value)
        => decimal.Round(value, 3, MidpointRounding.AwayFromZero).ToString("0.000", CultureInfo.InvariantCulture);
}
