namespace Shiny.Web.Models;

/// <summary>Choisit l'URL d'image à afficher et refuse tout ce qui n'est pas une image du site ou une URL http(s).</summary>
public static class ProductImageUrl
{
    public const string Fallback = "/images/placeholders/placeholder.svg";

    // Des visuels de remplacement existent pour les 7 catégories initiales.
    private const int MaxPlaceholderCategory = 7;

    public static string Resolve(string? url, int? categoryId = null)
    {
        if (!string.IsNullOrWhiteSpace(url))
        {
            var value = url.Trim();

            // Chemin du site (/images/products/...). « // » désignerait un autre site : refusé.
            if (value.StartsWith('/') && !value.StartsWith("//"))
            {
                return value;
            }

            if (Uri.TryCreate(value, UriKind.Absolute, out var absolute))
            {
                return absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps
                    ? value
                    : Placeholder(categoryId);   // javascript:, data:, file: ...
            }

            // Simple nom de fichier : il est dans wwwroot/images/products.
            if (!value.Contains("..") && !value.Contains('\\') && !value.Contains(':'))
            {
                return "/images/products/" + value;
            }
        }

        return Placeholder(categoryId);
    }

    private static string Placeholder(int? categoryId)
        => categoryId is >= 1 and <= MaxPlaceholderCategory
            ? $"/images/placeholders/placeholder-{categoryId}.svg"
            : Fallback;
}
