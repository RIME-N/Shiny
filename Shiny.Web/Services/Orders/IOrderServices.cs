using Shiny.Web.Models.Entities;
using Shiny.Web.ViewModels.Orders;

namespace Shiny.Web.Services.Orders;

public enum OrderChangeResult
{
    Changed,
    NotFound,
    Forbidden,
    InvalidTransition
}

/// <summary>Lecture des commandes : celles d'un client (jamais celles d'un autre) et l'ensemble pour l'administration.</summary>
public interface IOrderQueryService
{
    Task<OrderListViewModel> ListForUserAsync(string userId, int page, CancellationToken ct = default);

    /// <summary>
    /// Détail pour un client. Le résultat distingue « n'existe pas » de « appartient à quelqu'un d'autre » (TC16 : accès refusé).
    /// </summary>
    Task<(OrderDetailsViewModel? Order, bool Exists)> GetForUserAsync(string userId, string orderNumber, CancellationToken ct = default);

    Task<OrderListViewModel> ListForAdminAsync(
        string? query, OrderStatus? status, DateOnly? from, DateOnly? to, int page, CancellationToken ct = default);

    Task<OrderDetailsViewModel?> GetForAdminAsync(int id, CancellationToken ct = default);
}

/// <summary>Changements de statut : transitions contrôlées, stock restitué à l'annulation, historique et notification.</summary>
public interface IOrderStatusService
{
    /// <summary>Changement par un administrateur.</summary>
    Task<OrderChangeResult> ChangeByAdminAsync(int orderId, OrderStatus newStatus, string adminUserId, CancellationToken ct = default);

    /// <summary>Annulation par le client : seulement ses propres commandes, seulement tant qu'elles sont « En attente ».</summary>
    Task<OrderChangeResult> CancelByClientAsync(string userId, string orderNumber, CancellationToken ct = default);
}

public interface INotificationService
{
    Task<int> UnreadCountAsync(string userId, CancellationToken ct = default);
    Task<NotificationListViewModel> ListAsync(string userId, int page, CancellationToken ct = default);

    /// <summary>Marque lue UNE notification de CE client ; retourne le numéro de la commande liée (pour y rediriger).</summary>
    Task<string?> MarkReadAsync(string userId, int notificationId, CancellationToken ct = default);

    Task MarkAllReadAsync(string userId, CancellationToken ct = default);
}
