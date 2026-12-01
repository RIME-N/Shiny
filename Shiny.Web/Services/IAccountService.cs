using Microsoft.AspNetCore.Identity;
using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels;

namespace Shiny.Web.Services;

public interface IAccountService
{
    /// <summary>Crée un compte avec le rôle Client. En cas d'échec, rien n'est enregistré.</summary>
    Task<(IdentityResult Result, ApplicationUser? User)> RegisterClientAsync(RegisterViewModel model);
}
