using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Shiny.Web.Services.Contact;

public enum FormTokenResult
{
    Valid,
    Invalid,
    TooFast,
    Expired
}

/// <summary>
/// Anti-spam sans service externe : un jeton signé contient l'heure d'affichage du formulaire.
/// Un robot qui poste instantanément, ou avec un jeton falsifié ou périmé, est refusé.
/// </summary>
public class ContactSpamGuard(IDataProtectionProvider provider, TimeProvider clock)
{
    public static readonly TimeSpan MinimumDelay = TimeSpan.FromSeconds(3);
    public static readonly TimeSpan MaximumAge = TimeSpan.FromHours(2);

    private readonly IDataProtector protector = provider.CreateProtector("Shiny.Contact.FormToken.v1");

    public string CreateToken()
        => protector.Protect(clock.GetUtcNow().ToUnixTimeSeconds().ToString());

    public FormTokenResult Validate(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return FormTokenResult.Invalid;
        }

        try
        {
            var raw = protector.Unprotect(token);
            if (!long.TryParse(raw, out var seconds))
            {
                return FormTokenResult.Invalid;
            }

            var age = clock.GetUtcNow() - DateTimeOffset.FromUnixTimeSeconds(seconds);
            if (age < MinimumDelay)
            {
                return FormTokenResult.TooFast;
            }

            return age > MaximumAge ? FormTokenResult.Expired : FormTokenResult.Valid;
        }
        catch (CryptographicException)
        {
            return FormTokenResult.Invalid;
        }
    }
}
