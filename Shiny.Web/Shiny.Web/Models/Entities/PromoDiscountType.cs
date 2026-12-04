namespace Shiny.Web.Models.Entities;

public enum PromoDiscountType
{
    /// <summary>Pourcentage du montant des articles (1 à 100).</summary>
    Percentage = 0,

    /// <summary>Montant fixe en dinars, jamais supérieur au montant des articles.</summary>
    FixedAmount = 1
}
