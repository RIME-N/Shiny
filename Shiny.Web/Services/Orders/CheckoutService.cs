using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Carts;
using Shiny.Web.Services.Promo;
using Shiny.Web.ViewModels.Orders;

namespace Shiny.Web.Services.Orders;

public class CheckoutService(
    ApplicationDbContext db,
    ICartService cart,
    IPromoCodeService promo,
    IEnumerable<IOrderLifecycle> lifecycles,
    TimeProvider timeProvider,
    ILogger<CheckoutService> logger) : ICheckoutService
{
    public async Task<CheckoutResult> PlaceOrderAsync(string userId, CheckoutFormViewModel form, CancellationToken ct = default)
    {
        // TC13 : carte et chèque ne sont pas disponibles, quoi que le navigateur envoie.
        if (!OrderRules.IsPaymentMethodAvailable(form.PaymentMethod))
        {
            return new(CheckoutOutcome.PaymentUnavailable, Message: "Ce mode de paiement n'est pas disponible. Choisissez le paiement à la livraison.");
        }

        if (!Governorates.All.Contains(form.Region))
        {
            return new(CheckoutOutcome.Failed, Message: "Choisissez un gouvernorat dans la liste.");
        }

        // 1) Panier recalculé par le serveur : prix, soldes, code promo, disponibilités.
        var current = await cart.GetCartAsync(userId, ct);
        if (current.IsEmpty)
        {
            return new(CheckoutOutcome.CartEmpty, Message: "Votre panier est vide.");
        }

        if (!current.CanCheckout)
        {
            return new(CheckoutOutcome.CartHasIssues, Message: "Certains articles ne sont plus disponibles dans la quantité demandée. Corrigez votre panier.");
        }

        var applied = await promo.GetAppliedAsync(userId, current.Subtotal, current.ProductDiscountTotal, current.NonDiscountedSubtotal, ct);
        if (applied is not null && !applied.Evaluation.IsValid)
        {
            return new(CheckoutOutcome.PromoNoLongerValid,
                $"Le code {applied.Code} n'est plus valide : {applied.Evaluation.Message} Retirez-le du panier ou corrigez-le avant de commander.");
        }

        var variantIds = current.Lines.Select(l => l.VariantId).ToList();
        var skus = await db.ProductVariants.AsNoTracking()
            .Where(v => variantIds.Contains(v.Id))
            .ToDictionaryAsync(v => v.Id, v => v.Sku, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            // 2) Stock : une instruction par ligne, « retirer seulement s'il en reste assez ». Deux clients qui achètent
            //    le dernier article en même temps : le second reçoit 0 ligne modifiée, le stock ne devient jamais négatif (TC15).
            //    Lignes triées par variante : deux commandes simultanées verrouillent dans le même ordre (pas d'interblocage).
            foreach (var line in current.Lines.OrderBy(l => l.VariantId))
            {
                var quantity = line.Quantity;
                var updated = await db.ProductVariants
                    .Where(v => v.Id == line.VariantId && v.IsActive && v.StockQuantity >= quantity)
                    .ExecuteUpdateAsync(s => s.SetProperty(v => v.StockQuantity, v => v.StockQuantity - quantity), ct);

                if (updated == 0)
                {
                    await tx.RollbackAsync(ct);
                    return new(CheckoutOutcome.StockChanged,
                        Message: $"« {line.ProductName} » n'est plus disponible en quantité suffisante. Votre panier n'a pas été validé.");
                }
            }

            // 3) Commande, lignes et adresse figées.
            var now = timeProvider.GetUtcNow();
            var order = new Order
            {
                OrderNumber = await NewUniqueNumberAsync(now, ct),
                UserId = userId,
                OrderDate = now.UtcDateTime,
                Status = OrderStatus.Pending,
                PaymentMethod = PaymentMethod.CashOnDelivery,
                PaymentStatus = PaymentStatus.PayableOnDelivery,
                Subtotal = current.Subtotal,
                ProductDiscountTotal = current.ProductDiscountTotal,
                CouponDiscountTotal = current.PromoDiscountTotal,
                ShippingCost = current.DeliveryFee,
                TotalAmount = current.Total,
                PromoCodeId = applied?.PromoCodeId,
                PromoCodeSnapshot = applied?.Code,
                Address = new OrderAddress
                {
                    RecipientFirstName = form.RecipientFirstName.Trim(),
                    RecipientLastName = form.RecipientLastName.Trim(),
                    PhoneNumber = form.PhoneNumber.Trim(),
                    AddressLine = form.AddressLine.Trim(),
                    City = form.City.Trim(),
                    Region = form.Region,
                    AdditionalInformation = string.IsNullOrWhiteSpace(form.AdditionalInformation) ? null : form.AdditionalInformation.Trim()
                }
            };

            foreach (var line in current.Lines)
            {
                order.Items.Add(new OrderItem
                {
                    ProductId = line.ProductId,
                    ProductVariantId = line.VariantId,
                    ProductNameSnapshot = line.ProductName,
                    VariantNameSnapshot = line.VariantName,
                    SkuSnapshot = skus.GetValueOrDefault(line.VariantId),
                    RegularUnitPrice = line.RegularUnitPrice,
                    UnitPrice = line.UnitPrice,
                    Quantity = line.Quantity,
                    DiscountAmount = line.DiscountTotal,
                    LineTotal = line.LineTotal
                });
            }

            db.Set<Order>().Add(order);
            await db.SaveChangesAsync(ct);

            // 4) Code promo : compteur incrémenté sans jamais dépasser la limite globale (règle 20).
            if (applied is not null && current.PromoDiscountTotal > 0m)
            {
                var recorded = await promo.RecordUsageAsync(userId, applied.PromoCodeId, order.Id, current.PromoDiscountTotal, ct);
                if (!recorded)
                {
                    await tx.RollbackAsync(ct);
                    db.ChangeTracker.Clear();
                    return new(CheckoutOutcome.PromoNoLongerValid,
                        $"Le code {applied.Code} vient d'atteindre son nombre maximal d'utilisations. Retirez-le du panier pour commander.");
                }
            }

            // 5) Historique et notification (lot B), puis panier vidé (le code promo du panier aussi).
            foreach (var lifecycle in lifecycles)
            {
                lifecycle.OnCreated(order);
            }

            await db.SaveChangesAsync(ct);
            await cart.ClearAsync(userId, ct);
            await tx.CommitAsync(ct);

            return new(CheckoutOutcome.Created, order.OrderNumber);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Échec de la création de commande pour l'utilisateur {UserId}.", userId);
            try { await tx.RollbackAsync(CancellationToken.None); } catch { /* la transaction est déjà terminée */ }
            db.ChangeTracker.Clear();
            return new(CheckoutOutcome.Failed, Message: "La commande n'a pas pu être enregistrée. Rien n'a été débité ni modifié : réessayez dans un instant.");
        }
    }

    public async Task<OrderConfirmationViewModel?> GetConfirmationAsync(string userId, string orderNumber, CancellationToken ct = default)
    {
        var number = (orderNumber ?? string.Empty).Trim().ToUpperInvariant();

        // La condition « UserId == userId » est dans la requête : la commande d'un autre client n'est jamais lue.
        var row = await db.Set<Order>().AsNoTracking()
            .Where(o => o.OrderNumber == number && o.UserId == userId)
            .Select(o => new
            {
                o.OrderNumber, o.OrderDate, o.TotalAmount, o.PaymentMethod,
                o.Address!.RecipientFirstName, o.Address!.RecipientLastName,
                o.Address!.AddressLine, o.Address!.City, o.Address!.Region
            })
            .FirstOrDefaultAsync(ct);

        return row is null
            ? null
            : new OrderConfirmationViewModel
            {
                OrderNumber = row.OrderNumber,
                OrderDate = row.OrderDate,
                TotalAmount = row.TotalAmount,
                PaymentLabel = OrderRules.Label(row.PaymentMethod),
                RecipientName = $"{row.RecipientFirstName} {row.RecipientLastName}",
                AddressText = $"{row.AddressLine}, {row.City}, {row.Region}"
            };
    }

    private async Task<string> NewUniqueNumberAsync(DateTimeOffset now, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var number = OrderRules.NewOrderNumber(now);
            if (!await db.Set<Order>().AnyAsync(o => o.OrderNumber == number, ct))
            {
                return number;
            }
        }

        throw new InvalidOperationException("Impossible de générer un numéro de commande unique.");
    }
}
