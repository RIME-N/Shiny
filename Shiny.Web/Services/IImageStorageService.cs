namespace Shiny.Web.Services;

/// <summary>Enregistrement sécurisé des images de produits et de variantes.</summary>
public interface IImageStorageService
{
    /// <summary>Retourne un message d'erreur en français, ou null si l'image est acceptable.</summary>
    Task<string?> ValidateAsync(IFormFile file, CancellationToken cancellationToken = default);

    /// <summary>Enregistre l'image et retourne son URL relative (ex. /images/products/abc.jpg).</summary>
    /// <exception cref="InvalidOperationException">L'image n'est pas valide.</exception>
    Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default);

    /// <summary>Supprime le fichier correspondant à l'URL ; sans effet s'il n'existe pas.</summary>
    void Delete(string? imageUrl);
}
