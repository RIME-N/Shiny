using Shiny.Web.Models.Entities;

namespace Shiny.Web.Services.Orders;

/// <summary>
/// Point d'extension de la commande. Le lot A fournit une version vide ; le lot B (suivi) la remplace par une version
/// qui enregistre l'historique des statuts et les notifications.
/// Les méthodes AJOUTENT des lignes au contexte sans appeler SaveChanges : l'appelant les enregistre dans SA transaction,
/// donc la commande et son historique sont créés (ou annulés) ensemble.
/// </summary>
public interface IOrderLifecycle
{
    /// <summary>Commande créée (statut « En attente »), avant l'enregistrement.</summary>
    void OnCreated(Order order);

    /// <summary>Statut modifié par l'administration ou par le client.</summary>
    void OnStatusChanged(Order order, OrderStatus oldStatus, OrderStatus newStatus, string? changedByUserId);
}

public sealed class NullOrderLifecycle : IOrderLifecycle
{
    public void OnCreated(Order order) { }
    public void OnStatusChanged(Order order, OrderStatus oldStatus, OrderStatus newStatus, string? changedByUserId) { }
}
