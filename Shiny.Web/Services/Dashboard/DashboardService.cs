using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Orders;
using Shiny.Web.ViewModels.Dashboard;

namespace Shiny.Web.Services.Dashboard;

public class DashboardService(ApplicationDbContext db, TimeProvider timeProvider) : IDashboardService
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public async Task<DashboardViewModel> GetAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var start = DashboardRules.StartOfDayUtc(from);
        var endExclusive = DashboardRules.StartOfDayUtc(to.AddDays(1));
        var today = DashboardRules.TunisiaDay(timeProvider.GetUtcNow().UtcDateTime);

        var orders = db.Set<Order>().AsNoTracking().Where(o => o.OrderDate >= start && o.OrderDate < endExclusive);
        var delivered = orders.Where(o => o.Status == OrderStatus.Delivered);
        var clients = ClientQuery.Clients(db);

        var model = new DashboardViewModel { From = from, To = to };

        // Les requêtes s'exécutent l'une après l'autre : un DbContext ne gère pas deux requêtes en parallèle.
        model.ActiveProducts = await db.Products.CountAsync(p => p.IsActive, ct);
        model.PendingOrders = await db.Set<Order>().CountAsync(o => o.Status == OrderStatus.Pending, ct);
        model.OutOfStockCount = await db.ProductVariants.CountAsync(v => v.IsActive && v.StockQuantity <= 0, ct);
        model.LowStockCount = await db.ProductVariants.CountAsync(v => v.IsActive && v.StockQuantity > 0 && v.StockQuantity <= v.LowStockThreshold, ct);
        model.ClientCount = await clients.CountAsync(ct);
        model.NewClients = await clients.CountAsync(u => u.CreatedAt >= start && u.CreatedAt < endExclusive, ct);

        // Commandes par statut
        var byStatus = await orders.GroupBy(o => o.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync(ct);
        model.OrdersCount = byStatus.Sum(s => s.Count);
        model.OrdersByStatus = Enum.GetValues<OrderStatus>()
            .Select(s => new LabelValue(OrderRules.Label(s), byStatus.FirstOrDefault(b => b.Status == s)?.Count ?? 0))
            .ToList();

        // Chiffre d'affaires et courbe : commandes livrées
        var deliveredRows = await delivered.Select(o => new { o.OrderDate, o.TotalAmount }).ToListAsync(ct);
        model.DeliveredCount = deliveredRows.Count;
        model.Revenue = deliveredRows.Sum(r => r.TotalAmount);
        model.SeriesByMonth = DashboardRules.GroupByMonth(from, to);
        model.RevenueSeries = BuildSeries(deliveredRows.Select(r => (DashboardRules.TunisiaDay(r.OrderDate), r.TotalAmount)), from, to, model.SeriesByMonth);

        // Meilleurs produits (quantités livrées)
        var top = await db.Set<OrderItem>().AsNoTracking()
            .Where(i => i.Order!.Status == OrderStatus.Delivered && i.Order!.OrderDate >= start && i.Order!.OrderDate < endExclusive)
            .GroupBy(i => i.ProductId)
            .Select(g => new { Name = g.Max(i => i.ProductNameSnapshot), Quantity = g.Sum(i => i.Quantity), Amount = g.Sum(i => i.LineTotal) })
            .OrderByDescending(g => g.Quantity).ThenBy(g => g.Name)
            .Take(5)
            .ToListAsync(ct);
        model.TopProducts = top.Select(t => new LabelValue(t.Name!, t.Quantity, $"{t.Quantity} vendu(s) · {Models.Money.Format(t.Amount)}")).ToList();

        // Gouvernorats de livraison
        var regions = await delivered
            .GroupBy(o => o.Address!.Region)
            .Select(g => new { Region = g.Key, Count = g.Count(), Amount = g.Sum(o => o.TotalAmount) })
            .OrderByDescending(g => g.Count).ThenBy(g => g.Region)
            .Take(8)
            .ToListAsync(ct);
        model.Regions = regions.Select(r => new LabelValue(r.Region, r.Count, $"{r.Count} commande(s) · {Models.Money.Format(r.Amount)}")).ToList();

        // Tranches d'âge des clients ayant une commande livrée sur la période (agrégé : une personne = une fois)
        var births = await delivered.Select(o => new { o.UserId, o.User!.DateOfBirth }).Distinct().ToListAsync(ct);
        var bands = births.GroupBy(b => DashboardRules.AgeBand(b.DateOfBirth, today)).ToDictionary(g => g.Key, g => g.Count());
        model.AgeBands = DashboardRules.AgeBands.Select(b => new LabelValue(b, bands.GetValueOrDefault(b))).ToList();

        // Alertes de stock
        model.LowStock = await db.ProductVariants.AsNoTracking()
            .Where(v => v.IsActive && v.StockQuantity <= v.LowStockThreshold)
            .OrderBy(v => v.StockQuantity).ThenBy(v => v.Product!.Name)
            .Take(8)
            .Select(v => new LowStockItemViewModel
            {
                VariantId = v.Id, ProductId = v.ProductId, ProductName = v.Product!.Name,
                VariantName = v.VariantName, Quantity = v.StockQuantity, Threshold = v.LowStockThreshold
            })
            .ToListAsync(ct);

        return model;
    }

    /// <summary>Une valeur par jour (ou par mois) de la période, y compris les jours sans vente.</summary>
    private static List<LabelValue> BuildSeries(IEnumerable<(DateOnly Day, decimal Amount)> rows, DateOnly from, DateOnly to, bool byMonth)
    {
        var list = new List<LabelValue>();
        if (byMonth)
        {
            var sums = rows.GroupBy(r => (r.Day.Year, r.Day.Month)).ToDictionary(g => g.Key, g => g.Sum(r => r.Amount));
            for (var m = new DateOnly(from.Year, from.Month, 1); m <= to; m = m.AddMonths(1))
            {
                list.Add(new LabelValue(m.ToString("MMM yy", Fr), sums.GetValueOrDefault((m.Year, m.Month))));
            }
        }
        else
        {
            var sums = rows.GroupBy(r => r.Day).ToDictionary(g => g.Key, g => g.Sum(r => r.Amount));
            for (var d = from; d <= to; d = d.AddDays(1))
            {
                list.Add(new LabelValue(d.ToString("dd/MM", Fr), sums.GetValueOrDefault(d)));
            }
        }

        return list;
    }
}
