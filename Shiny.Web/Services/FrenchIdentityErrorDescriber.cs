using Microsoft.AspNetCore.Identity;

namespace Shiny.Web.Services;

/// <summary>Messages d'erreur d'Identity en français.</summary>
public class FrenchIdentityErrorDescriber : IdentityErrorDescriber
{
    private const string EmailTaken = "Un compte existe déjà avec cette adresse e-mail.";

    private static IdentityError Error(string code, string description)
        => new() { Code = code, Description = description };

    public override IdentityError DefaultError()
        => Error(nameof(DefaultError), "Une erreur est survenue. Réessayez.");

    public override IdentityError ConcurrencyFailure()
        => Error(nameof(ConcurrencyFailure), "Ces données ont été modifiées entre-temps. Réessayez.");

    public override IdentityError DuplicateEmail(string email)
        => Error(nameof(DuplicateEmail), EmailTaken);

    public override IdentityError DuplicateUserName(string userName)
        => Error(nameof(DuplicateUserName), EmailTaken);

    public override IdentityError InvalidEmail(string? email)
        => Error(nameof(InvalidEmail), "Adresse e-mail non valide.");

    public override IdentityError InvalidUserName(string? userName)
        => Error(nameof(InvalidUserName), "Adresse e-mail non valide.");

    public override IdentityError PasswordTooShort(int length)
        => Error(nameof(PasswordTooShort), $"Le mot de passe doit contenir au moins {length} caractères.");

    public override IdentityError PasswordRequiresDigit()
        => Error(nameof(PasswordRequiresDigit), "Le mot de passe doit contenir au moins un chiffre.");

    public override IdentityError PasswordRequiresLower()
        => Error(nameof(PasswordRequiresLower), "Le mot de passe doit contenir au moins une minuscule.");

    public override IdentityError PasswordRequiresUpper()
        => Error(nameof(PasswordRequiresUpper), "Le mot de passe doit contenir au moins une majuscule.");

    public override IdentityError PasswordRequiresNonAlphanumeric()
        => Error(nameof(PasswordRequiresNonAlphanumeric), "Le mot de passe doit contenir au moins un caractère spécial.");

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars)
        => Error(nameof(PasswordRequiresUniqueChars), $"Le mot de passe doit contenir au moins {uniqueChars} caractères différents.");

    public override IdentityError PasswordMismatch()
        => Error(nameof(PasswordMismatch), "Mot de passe actuel incorrect.");
}
