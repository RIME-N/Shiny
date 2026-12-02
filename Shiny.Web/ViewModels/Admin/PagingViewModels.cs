namespace Shiny.Web.ViewModels.Admin;

/// <summary>Une page de résultats pour les listes de l'administration.</summary>
public class AdminPagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public int TotalCount { get; init; }

    public int TotalPages =>
        PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}

/// <summary>Données du composant de pagination (_Pager) : conserve les critères de recherche et de filtre.</summary>
public class PagerViewModel
{
    public PagerViewModel(int page, int totalPages, string action, Dictionary<string, string> routeValues)
    {
        Page = page;
        TotalPages = totalPages;
        Action = action;
        RouteValues = routeValues;
    }

    public int Page { get; }
    public int TotalPages { get; }
    public string Action { get; }
    public Dictionary<string, string> RouteValues { get; }
}
