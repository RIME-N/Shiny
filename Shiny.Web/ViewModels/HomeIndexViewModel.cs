using Shiny.Web.Services.Catalog;

namespace Shiny.Web.ViewModels;

public class HomeIndexViewModel
{
    public IReadOnlyList<ProductCardViewModel> Latest { get; set; } = [];
    public IReadOnlyList<CategorySummary> Categories { get; set; } = [];
}
