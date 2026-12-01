namespace Shiny.Web.Models;

/// <summary>Noms des rôles. Exemple : [Authorize(Roles = Roles.Admin)].</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Client = "Client";

    public static readonly IReadOnlyList<string> All = [Admin, Client];
}
