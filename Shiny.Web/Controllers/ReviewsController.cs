using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shiny.Web.Services.Reviews;
using Shiny.Web.ViewModels.Reviews;

namespace Shiny.Web.Controllers;

[Authorize]
[AutoValidateAntiforgeryToken]
public class ReviewsController(IReviewService reviews) : Controller
{
    [HttpPost]
    public async Task<IActionResult> Save(ReviewFormViewModel form, CancellationToken ct)
    {
        var back = Url.Action("Details", "Catalog", new { area = "", id = form.ProductId }) + "#reviews";

        if (!ModelState.IsValid)
        {
            TempData["AccountMessage"] = "Votre avis n'a pas été enregistré : choisissez une note de 1 à 5 (commentaire de 1000 caractères maximum).";
            return Redirect(back);
        }

        var result = await reviews.SaveAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!, form.ProductId, form.Rating, form.Comment, ct);

        switch (result)
        {
            case ReviewSaveResult.ProductNotFound:
                return NotFound();
            case ReviewSaveResult.NotEligible:
                TempData["AccountMessage"] = "Vous pourrez donner votre avis une fois une commande contenant ce produit livrée.";
                break;
            case ReviewSaveResult.InvalidRating:
                TempData["AccountMessage"] = "Choisissez une note de 1 à 5.";
                break;
            case ReviewSaveResult.Updated:
                TempData["AccountMessage"] = "Votre avis a été modifié. Merci !";
                break;
            default:
                TempData["AccountMessage"] = "Merci pour votre avis !";
                break;
        }

        return Redirect(back);
    }
}
