using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Shiny.Web.Binding;

/// <summary>
/// Lit un montant décimal quel que soit le séparateur saisi : « 12.500 » ou « 12,500 ».
/// Évite l'erreur « valeur non valide » sur un Windows en français, dont la culture attend une virgule
/// alors que les champs HTML de type number envoient toujours un point.
/// À utiliser avec [ModelBinder(typeof(InvariantDecimalModelBinder))] sur un decimal ou un decimal?.
/// </summary>
public class InvariantDecimalModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        ArgumentNullException.ThrowIfNull(bindingContext);

        var isNullable = Nullable.GetUnderlyingType(bindingContext.ModelType) is not null;
        var result = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);

        if (result == ValueProviderResult.None)
        {
            if (!isNullable)
            {
                bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, "Ce montant est obligatoire.");
            }

            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, result);

        var raw = result.FirstValue?.Trim();

        if (string.IsNullOrEmpty(raw))
        {
            if (isNullable)
            {
                bindingContext.Result = ModelBindingResult.Success(null);
            }
            else
            {
                bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, "Ce montant est obligatoire.");
            }

            return Task.CompletedTask;
        }

        var normalized = raw.Replace(" ", string.Empty).Replace(',', '.');

        if (decimal.TryParse(
                normalized,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var value))
        {
            bindingContext.Result = ModelBindingResult.Success(value);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(
                bindingContext.ModelName,
                "Montant invalide : utilisez des chiffres (ex. 12.500).");
        }

        return Task.CompletedTask;
    }
}
