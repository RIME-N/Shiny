using Shiny.Web.Data;
using Shiny.Web.Models;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Dashboard;

public static class ClientQuery
{
    /// <summary>Comptes clients : tous les comptes qui ne sont pas administrateurs.</summary>
    public static IQueryable<ApplicationUser> Clients(ApplicationDbContext db)
        => db.Users.Where(u => !db.UserRoles.Any(ur =>
            ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Admin)));
}
