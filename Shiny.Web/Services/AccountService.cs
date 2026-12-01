using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models;
using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels;

namespace Shiny.Web.Services;

public class AccountService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager) : IAccountService
{
    public async Task<(IdentityResult Result, ApplicationUser? User)> RegisterClientAsync(RegisterViewModel model)
    {
        var email = model.Email.Trim();

        // Le rôle est fixé ici, côté serveur : le formulaire ne peut pas le choisir.
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            PhoneNumber = model.PhoneNumber.Trim(),
            ProfileAddress = model.ProfileAddress.Trim(),
            City = model.City.Trim(),
            Region = model.Region,
            DateOfBirth = model.DateOfBirth,
            Gender = model.Gender
        };

        try
        {
            // Compte et rôle sont enregistrés ensemble ou pas du tout.
            await using var transaction = await db.Database.BeginTransactionAsync();

            var result = await userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                return (result, null);
            }

            result = await userManager.AddToRoleAsync(user, Roles.Client);
            if (!result.Succeeded)
            {
                return (result, null);
            }

            await transaction.CommitAsync();
            return (result, user);
        }
        catch (DbUpdateException)
        {
            // Deux inscriptions simultanées avec la même adresse : l'index unique refuse la seconde.
            db.ChangeTracker.Clear();
            if (await userManager.FindByEmailAsync(email) is null)
            {
                throw;
            }

            return (IdentityResult.Failed(userManager.ErrorDescriber.DuplicateEmail(email)), null);
        }
    }
}
