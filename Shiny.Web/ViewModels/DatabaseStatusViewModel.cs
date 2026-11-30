namespace Shiny.Web.ViewModels;

public class DatabaseStatusViewModel
{
    public bool CanConnect { get; set; }
    public IReadOnlyList<string> Categories { get; set; } = [];
    public int ProductCount { get; set; }
    public string? ErrorMessage { get; set; }
}
