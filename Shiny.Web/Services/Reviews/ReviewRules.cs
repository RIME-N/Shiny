namespace Shiny.Web.Services.Reviews;

/// <summary>Règles des avis sans accès à la base (testables en partie 10).</summary>
public static class ReviewRules
{
    public const int MaxCommentLength = 1000;

    public static bool IsValidRating(int rating) => rating is >= 1 and <= 5;

    /// <summary>Commentaire facultatif : espaces retirés, vide devient null, coupé à la longueur maximale.</summary>
    public static string? NormalizeComment(string? comment)
    {
        var text = (comment ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            return null;
        }

        return text.Length > MaxCommentLength ? text[..MaxCommentLength] : text;
    }

    /// <summary>Moyenne arrondie à une décimale (4,25 devient 4,3).</summary>
    public static double RoundAverage(double average) => Math.Round(average, 1, MidpointRounding.AwayFromZero);

    /// <summary>« Sarra B. » : le prénom et l'initiale du nom, jamais le nom complet ni l'e-mail.</summary>
    public static string DisplayName(string? firstName, string? lastName)
    {
        var first = (firstName ?? string.Empty).Trim();
        var last = (lastName ?? string.Empty).Trim();
        if (first.Length == 0)
        {
            return "Cliente SHINY";
        }

        return last.Length == 0 ? first : $"{first} {char.ToUpperInvariant(last[0])}.";
    }
}
