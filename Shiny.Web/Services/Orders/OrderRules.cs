using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Orders;

/// <summary>Règles des commandes sans accès à la base : numéros, statuts, transitions (§ 9.1). Testables (partie 10).</summary>
public static class OrderRules
{
    // Sans 0/O, 1/I/L : un numéro dicté au téléphone ne se confond pas.
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    /// <summary>« SH-261206-K7M2QX » : jour de la commande (heure de Tunisie) puis 6 caractères aléatoires.</summary>
    public static string NewOrderNumber(DateTimeOffset utcNow, Random? random = null)
    {
        var rng = random ?? Random.Shared;
        var day = utcNow.ToOffset(Promo.PromoRules.TunisiaOffset).ToString("yyMMdd");
        var suffix = string.Create(6, rng, static (span, r) =>
        {
            for (var i = 0; i < span.Length; i++)
            {
                span[i] = Alphabet[r.Next(Alphabet.Length)];
            }
        });
        return $"SH-{day}-{suffix}";
    }

    /// <summary>Date affichée à l'écran : heure de Tunisie, quel que soit le fuseau du serveur.</summary>
    public static string Local(DateTime utc)
        => DateTime.SpecifyKind(utc, DateTimeKind.Utc).Add(Promo.PromoRules.TunisiaOffset)
            .ToString("dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture);

    public static string Label(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "En attente",
        OrderStatus.Confirmed => "Confirmée",
        OrderStatus.Preparing => "En préparation",
        OrderStatus.Shipping => "En cours de livraison",
        OrderStatus.Delivered => "Livrée",
        OrderStatus.Cancelled => "Annulée",
        _ => string.Empty
    };

    /// <summary>Classe CSS de la pastille de statut (couleur ET texte : le sens ne repose jamais sur la couleur seule).</summary>
    public static string BadgeClass(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "shiny-status-pending",
        OrderStatus.Confirmed or OrderStatus.Preparing => "shiny-status-progress",
        OrderStatus.Shipping => "shiny-status-shipping",
        OrderStatus.Delivered => "shiny-status-done",
        OrderStatus.Cancelled => "shiny-status-cancelled",
        _ => "shiny-status-pending"
    };

    public static string Label(PaymentMethod method) => method switch
    {
        PaymentMethod.CashOnDelivery => "Paiement à la livraison",
        PaymentMethod.Card => "Carte bancaire (indisponible)",
        PaymentMethod.Cheque => "Chèque (indisponible)",
        _ => string.Empty
    };

    public static string Label(PaymentStatus status) => status switch
    {
        PaymentStatus.PayableOnDelivery => "À payer à la livraison",
        PaymentStatus.PaidOnDelivery => "Payée à la livraison",
        PaymentStatus.Cancelled => "Annulé",
        _ => string.Empty
    };

    /// <summary>Seul le paiement à la livraison est autorisé dans la première version (règle 12, TC13).</summary>
    public static bool IsPaymentMethodAvailable(PaymentMethod method) => method == PaymentMethod.CashOnDelivery;

    /// <summary>
    /// Transitions autorisées (§ 9.1) : on avance d'une étape à la fois. On peut annuler tant que la commande n'est pas
    /// partie en livraison. « Livrée » et « Annulée » sont définitifs.
    /// </summary>
    public static IReadOnlyList<OrderStatus> NextStatuses(OrderStatus current) => current switch
    {
        OrderStatus.Pending => [OrderStatus.Confirmed, OrderStatus.Cancelled],
        OrderStatus.Confirmed => [OrderStatus.Preparing, OrderStatus.Cancelled],
        OrderStatus.Preparing => [OrderStatus.Shipping, OrderStatus.Cancelled],
        OrderStatus.Shipping => [OrderStatus.Delivered],
        _ => []
    };

    public static bool CanTransition(OrderStatus from, OrderStatus to) => NextStatuses(from).Contains(to);

    /// <summary>Annulation par le client : tant que la commande est « En attente » (décision de l'équipe).</summary>
    public static bool CanClientCancel(OrderStatus status) => status == OrderStatus.Pending;

    /// <summary>Le stock est décrémenté à la confirmation par le client et restitué si la commande est annulée.</summary>
    public static bool RestoresStockOnCancel(OrderStatus from) => from is OrderStatus.Pending or OrderStatus.Confirmed or OrderStatus.Preparing;

    /// <summary>Statut qui compte comme « vente » dans les statistiques (partie 8) : seules les commandes livrées.</summary>
    public static bool CountsAsSale(OrderStatus status) => status == OrderStatus.Delivered;
}
