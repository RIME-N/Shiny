using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;
using Shiny.Web.Models;
using Shiny.Web.ViewModels.Orders;

namespace Shiny.Web.Services.Orders;

public class OrderQueryService(ApplicationDbContext db) : IOrderQueryService
{
    private const int PageSize = 10;

    public async Task<OrderListViewModel> ListForUserAsync(string userId, int page, CancellationToken ct = default)
    {
        var query = db.Set<Order>().AsNoTracking().Where(o => o.UserId == userId);
        return await PageAsync(query, page, withCustomer: false, ct);
    }

    public async Task<(OrderDetailsViewModel? Order, bool Exists)> GetForUserAsync(string userId, string orderNumber, CancellationToken ct = default)
    {
        var number = (orderNumber ?? string.Empty).Trim().ToUpperInvariant();

        var owner = await db.Set<Order>().AsNoTracking()
            .Where(o => o.OrderNumber == number)
            .Select(o => new { o.Id, o.UserId })
            .FirstOrDefaultAsync(ct);

        if (owner is null)
        {
            return (null, false);
        }

        // Existe mais appartient à un autre client : on ne lit rien de plus (TC16).
        if (owner.UserId != userId)
        {
            return (null, true);
        }

        return (await LoadDetailsAsync(owner.Id, forAdmin: false, ct), true);
    }

    public async Task<OrderListViewModel> ListForAdminAsync(
        string? query, OrderStatus? status, DateOnly? from, DateOnly? to, int page, CancellationToken ct = default)
    {
        var orders = db.Set<Order>().AsNoTracking().AsQueryable();

        var text = (query ?? string.Empty).Trim();
        if (text.Length > 0)
        {
            var upper = text.ToUpperInvariant();
            orders = orders.Where(o =>
                o.OrderNumber.Contains(upper) ||
                o.User!.Email!.Contains(text) ||
                o.User!.FirstName.Contains(text) ||
                o.User!.LastName.Contains(text) ||
                o.Address!.PhoneNumber.Contains(text));
        }

        if (status is not null)
        {
            orders = orders.Where(o => o.Status == status);
        }

        // Jours de Tunisie (UTC+1) convertis en instants UTC.
        if (from is not null)
        {
            var start = from.Value.ToDateTime(TimeOnly.MinValue) - Promo.PromoRules.TunisiaOffset;
            orders = orders.Where(o => o.OrderDate >= start);
        }

        if (to is not null)
        {
            var endExclusive = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue) - Promo.PromoRules.TunisiaOffset;
            orders = orders.Where(o => o.OrderDate < endExclusive);
        }

        var model = await PageAsync(orders, page, withCustomer: true, ct);
        model.Query = text.Length > 0 ? text : null;
        model.Status = status;
        model.From = from;
        model.To = to;
        return model;
    }

    public Task<OrderDetailsViewModel?> GetForAdminAsync(int id, CancellationToken ct = default)
        => LoadDetailsAsync(id, forAdmin: true, ct);

    private async Task<OrderListViewModel> PageAsync(IQueryable<Order> query, int page, bool withCustomer, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await query
            .OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id)
            .Skip((page - 1) * PageSize).Take(PageSize)
            .Select(o => new OrderRowViewModel
            {
                Id = o.Id,
                OrderNumber = o.OrderNumber,
                OrderDate = o.OrderDate,
                Status = o.Status,
                TotalAmount = o.TotalAmount,
                ItemCount = o.Items.Sum(i => i.Quantity),
                Region = withCustomer ? o.Address!.Region : null,
                CustomerName = withCustomer ? o.User!.FirstName + " " + o.User!.LastName : null
            })
            .ToListAsync(ct);

        return new OrderListViewModel { Items = items, Page = page, TotalPages = totalPages, TotalCount = total };
    }

    private async Task<OrderDetailsViewModel?> LoadDetailsAsync(int id, bool forAdmin, CancellationToken ct)
    {
        var order = await db.Set<Order>().AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => new
            {
                o.Id, o.OrderNumber, o.OrderDate, o.Status, o.PaymentMethod, o.PaymentStatus,
                o.Subtotal, o.ProductDiscountTotal, o.CouponDiscountTotal, o.PromoCodeSnapshot, o.ShippingCost, o.TotalAmount,
                o.UserId,
                CustomerFirst = o.User!.FirstName, CustomerLast = o.User!.LastName, CustomerEmail = o.User!.Email,
                A = o.Address!
            })
            .FirstOrDefaultAsync(ct);

        if (order is null)
        {
            return null;
        }

        var items = await db.Set<OrderItem>().AsNoTracking()
            .Where(i => i.OrderId == id)
            .OrderBy(i => i.Id)
            .Select(i => new
            {
                i.ProductId, i.ProductNameSnapshot, i.VariantNameSnapshot, i.RegularUnitPrice, i.UnitPrice,
                i.Quantity, i.DiscountAmount, i.LineTotal,
                VariantImage = i.ProductVariant!.ImageUrl,
                MainImage = i.Product!.MainImageUrl,
                CategoryId = i.Product!.CategoryId
            })
            .ToListAsync(ct);

        var history = await db.Set<OrderStatusHistory>().AsNoTracking()
            .Where(h => h.OrderId == id)
            .OrderBy(h => h.ChangedAt).ThenBy(h => h.Id)
            .Select(h => new OrderHistoryEntryViewModel
            {
                OldStatus = h.OldStatus,
                NewStatus = h.NewStatus,
                ChangedAt = h.ChangedAt,
                // Le client voit « Boutique » / « Vous » ; seul l'administrateur voit le nom de l'auteur.
                ChangedBy = forAdmin && h.ChangedByUser != null ? h.ChangedByUser.FirstName + " " + h.ChangedByUser.LastName : null
            })
            .ToListAsync(ct);

        return new OrderDetailsViewModel
        {
            Id = order.Id,
            OrderNumber = order.OrderNumber,
            OrderDate = order.OrderDate,
            Status = order.Status,
            PaymentMethod = order.PaymentMethod,
            PaymentStatus = order.PaymentStatus,
            Amounts = new AmountsViewModel(
                order.Subtotal, order.ProductDiscountTotal, order.CouponDiscountTotal,
                order.PromoCodeSnapshot, order.ShippingCost, order.TotalAmount),
            RecipientName = $"{order.A.RecipientFirstName} {order.A.RecipientLastName}",
            PhoneNumber = order.A.PhoneNumber,
            AddressLine = order.A.AddressLine,
            City = order.A.City,
            Region = order.A.Region,
            AdditionalInformation = order.A.AdditionalInformation,
            CustomerName = forAdmin ? $"{order.CustomerFirst} {order.CustomerLast}" : null,
            CustomerEmail = forAdmin ? order.CustomerEmail : null,
            CustomerId = forAdmin ? order.UserId : null,
            Lines = items.Select(i => new OrderLineViewModel
            {
                ProductId = i.ProductId,
                ProductName = i.ProductNameSnapshot,
                VariantName = i.VariantNameSnapshot,
                RegularUnitPrice = i.RegularUnitPrice,
                UnitPrice = i.UnitPrice,
                Quantity = i.Quantity,
                DiscountAmount = i.DiscountAmount,
                LineTotal = i.LineTotal,
                ImageUrl = ProductImageUrl.Resolve(string.IsNullOrWhiteSpace(i.VariantImage) ? i.MainImage : i.VariantImage, i.CategoryId)
            }).ToList(),
            History = history
        };
    }
}
