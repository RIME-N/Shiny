namespace Shiny.Web.ViewModels.Carts;

public enum CartLineState
{
    /// <summary>Achetable dans la quantité demandée.</summary>
    Available,

    /// <summary>Le stock a baissé depuis l'ajout : la quantité demandée dépasse ce qui reste.</summary>
    LimitedStock,

    /// <summary>Variante, produit ou catégorie désactivé, ou stock épuisé.</summary>
    Unavailable
}

/// <summary>Une ligne de la page Panier. Tous les montants sont calculés par le serveur.</summary>
public class CartLineViewModel
{
    public int ItemId { get; set; }
    public int ProductId { get; set; }
    public int VariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public string? ColorName { get; set; }
    public string? ColorCode { get; set; }
    public string ImageUrl { get; set; } = string.Empty;

    /// <summary>Prix unitaire normal (sans solde).</summary>
    public decimal RegularUnitPrice { get; set; }

    /// <summary>Prix unitaire appliqué : prix soldé pendant une solde (partie 5), sinon prix normal.</summary>
    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    /// <summary>Quantité maximale proposée (stock disponible, plafonné à 10).</summary>
    public int MaxQuantity { get; set; }

    public CartLineState State { get; set; }

    public bool HasDiscount => UnitPrice < RegularUnitPrice;

    /// <summary>Total de la ligne au prix appliqué. Une ligne indisponible ne compte pas dans le total.</summary>
    public decimal LineTotal => State == CartLineState.Unavailable ? 0m : UnitPrice * Quantity;

    /// <summary>Total de la ligne au prix normal (sert au sous-total).</summary>
    public decimal RegularLineTotal => State == CartLineState.Unavailable ? 0m : RegularUnitPrice * Quantity;

    /// <summary>Économie due à la solde sur cette ligne.</summary>
    public decimal DiscountTotal => RegularLineTotal - LineTotal;

    public string? StateText => State switch
    {
        CartLineState.Unavailable => "Cet article n'est plus disponible.",
        CartLineState.LimitedStock => $"Stock insuffisant : {MaxQuantity} disponible{(MaxQuantity > 1 ? "s" : "")} au maximum.",
        _ => null
    };
}

/// <summary>Page Panier : lignes et récapitulatif.</summary>
public class CartViewModel
{
    public IReadOnlyList<CartLineViewModel> Lines { get; set; } = [];

    public bool IsEmpty => Lines.Count == 0;

    /// <summary>Nombre d'articles (somme des quantités).</summary>
    public int ItemCount => Lines.Sum(l => l.Quantity);

    public decimal Subtotal { get; set; }

    /// <summary>Soldes sur les produits (partie 5).</summary>
    public decimal ProductDiscountTotal { get; set; }

    /// <summary>Réduction du code promo (partie 4, lot B ; règles de cumul : partie 5, lot B).</summary>
    public decimal PromoDiscountTotal { get; set; }

    /// <summary>
    /// Montant des articles achetables SANS solde : base d'un code promo non cumulable
    /// (« pas de cumul sur un même article », décision de l'équipe).
    /// </summary>
    public decimal NonDiscountedSubtotal => Lines.Where(l => !l.HasDiscount).Sum(l => l.LineTotal);

    /// <summary>Frais de livraison fixes (Shop:DeliveryFee) ; 0 si aucun article achetable.</summary>
    public decimal DeliveryFee { get; set; }

    public decimal Total { get; set; }

    /// <summary>Au moins une ligne indisponible ou au-delà du stock : le client doit corriger avant de commander.</summary>
    public bool HasIssues => Lines.Any(l => l.State != CartLineState.Available);

    public bool CanCheckout => !IsEmpty && !HasIssues;
}
