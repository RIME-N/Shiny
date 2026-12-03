namespace Shiny.Web.Services.Carts;

public enum CartMessageType
{
    Success,
    Warning,
    Error
}

/// <summary>Résultat d'une opération sur le panier, avec le message à afficher au client.</summary>
public sealed record CartResult(bool Succeeded, CartMessageType Type, string Message, int? ProductId = null)
{
    public static CartResult Ok(string message, int? productId = null)
        => new(true, CartMessageType.Success, message, productId);

    /// <summary>Opération faite, mais pas exactement comme demandé (quantité limitée par le stock, par exemple).</summary>
    public static CartResult Limited(string message, int? productId = null)
        => new(true, CartMessageType.Warning, message, productId);

    public static CartResult Fail(string message, int? productId = null)
        => new(false, CartMessageType.Error, message, productId);
}
