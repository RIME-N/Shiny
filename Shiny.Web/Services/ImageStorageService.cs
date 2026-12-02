using System.Text;

namespace Shiny.Web.Services;

/// <summary>
/// Stocke les images dans wwwroot/images/products.
/// Contrôles : taille, extension autorisée, signature réelle du fichier (pas seulement l'extension).
/// Le nom du fichier enregistré est généré par le serveur : le nom envoyé par l'utilisateur n'est jamais réutilisé.
/// </summary>
public class ImageStorageService : IImageStorageService
{
    public const long MaxFileSizeBytes = 2 * 1024 * 1024; // 2 Mo
    public const string UrlPrefix = "/images/products/";

    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".jfif", ".png", ".webp"];

    private readonly string _folder;

    public ImageStorageService(IWebHostEnvironment environment)
    {
        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        _folder = Path.Combine(webRoot, "images", "products");
    }

    public async Task<string?> ValidateAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file.Length == 0)
        {
            return "Le fichier image est vide.";
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return "L'image dépasse la taille maximale de 2 Mo.";
        }

        var declared = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(declared))
        {
            return "Format refusé : utilisez une image JPG, JFIF, PNG ou WEBP.";
        }

        var detected = await DetectExtensionAsync(file, cancellationToken);
        if (detected is null)
        {
            return "Le contenu du fichier n'est pas une image JPG, JFIF, PNG ou WEBP valide.";
        }

        // .jpeg et .jfif sont des JPEG : ils sont enregistrés en .jpg (extension connue du serveur web).
        var declaredNormalized = declared is ".jpeg" or ".jfif" ? ".jpg" : declared;
        if (declaredNormalized != detected)
        {
            return "L'extension du fichier ne correspond pas à son contenu.";
        }

        return null;
    }

    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        var error = await ValidateAsync(file, cancellationToken);
        if (error is not null)
        {
            throw new InvalidOperationException(error);
        }

        var extension = await DetectExtensionAsync(file, cancellationToken)
                        ?? throw new InvalidOperationException("Image non reconnue.");

        Directory.CreateDirectory(_folder);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(_folder, fileName);

        await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.CopyToAsync(target, cancellationToken);

        return UrlPrefix + fileName;
    }

    public void Delete(string? imageUrl)
    {
        // Seuls les fichiers gérés par ce service (/images/products/...) peuvent être supprimés.
        if (string.IsNullOrWhiteSpace(imageUrl)
            || !imageUrl.StartsWith(UrlPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var fileName = Path.GetFileName(imageUrl);
        if (string.IsNullOrEmpty(fileName))
        {
            return;
        }

        var path = Path.Combine(_folder, fileName);

        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Fichier verrouillé : on ignore, l'enregistrement en base prime.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static async Task<string?> DetectExtensionAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var header = new byte[12];

        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);

        // JPEG : FF D8 FF
        if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            return ".jpg";
        }

        // PNG : 89 50 4E 47 0D 0A 1A 0A
        if (read >= 8
            && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
            && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
        {
            return ".png";
        }

        // WEBP : "RIFF" .... "WEBP"
        if (read >= 12
            && Encoding.ASCII.GetString(header, 0, 4) == "RIFF"
            && Encoding.ASCII.GetString(header, 8, 4) == "WEBP")
        {
            return ".webp";
        }

        return null;
    }
}
