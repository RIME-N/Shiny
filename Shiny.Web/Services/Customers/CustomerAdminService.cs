using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shiny.Web.Data;
using Shiny.Web.Models.Entities;
using Shiny.Web.Services.Dashboard;
using Shiny.Web.ViewModels.Customers;
using Shiny.Web.ViewModels.Orders;

namespace Shiny.Web.Services.Customers;

public class CustomerAdminService(ApplicationDbContext db, UserManager<ApplicationUser> users) : ICustomerAdminService
{
    private const int PageSize = 15;

    public async Task<CustomerListViewModel> ListAsync(string? query, string? state, int page, CancellationToken ct = default)
    {
        var clients = ClientQuery.Clients(db).AsNoTracking();

        var text = (query ?? string.Empty).Trim();
        if (text.Length > 0)
        {
            clients = clients.Where(u =>
                u.FirstName.Contains(text) || u.LastName.Contains(text) ||
                u.Email!.Contains(text) || (u.PhoneNumber != null && u.PhoneNumber.Contains(text)));
        }

        clients = state switch
        {
            "active" => clients.Where(u => u.IsActive),
            "inactive" => clients.Where(u => !u.IsActive),
            _ => clients
        };

        var total = await clients.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await clients
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ThenBy(u => u.Id)
            .Skip((page - 1) * PageSize).Take(PageSize)
            .Select(u => new CustomerRowViewModel
            {
                Id = u.Id,
                FullName = u.FirstName + " " + u.LastName,
                Email = u.Email,
                Phone = u.PhoneNumber,
                Region = u.Region,
                CreatedAt = u.CreatedAt,
                IsActive = u.IsActive,
                OrderCount = db.Set<Order>().Count(o => o.UserId == u.Id),
                TotalSpent = db.Set<Order>().Where(o => o.UserId == u.Id && o.Status == OrderStatus.Delivered).Sum(o => (decimal?)o.TotalAmount) ?? 0m
            })
            .ToListAsync(ct);

        return new CustomerListViewModel
        {
            Items = items, Page = page, TotalPages = totalPages, TotalCount = total,
            Query = text.Length > 0 ? text : null, State = state
        };
    }

    public async Task<CustomerDetailsViewModel?> GetAsync(string id, string currentAdminId, CancellationToken ct = default)
    {
        var user = await ClientQuery.Clients(db).AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return null;
        }

        var orders = db.Set<Order>().AsNoTracking().Where(o => o.UserId == id);

        var recent = await orders
            .OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id)
            .Take(20)
            .Select(o => new OrderRowViewModel
            {
                Id = o.Id, OrderNumber = o.OrderNumber, OrderDate = o.OrderDate, Status = o.Status,
                TotalAmount = o.TotalAmount, ItemCount = o.Items.Sum(i => i.Quantity)
            })
            .ToListAsync(ct);

        return new CustomerDetailsViewModel
        {
            Id = user.Id,
            FullName = $"{user.FirstName} {user.LastName}",
            Email = user.Email,
            Phone = user.PhoneNumber,
            Address = user.ProfileAddress,
            City = user.City,
            Region = user.Region,
            Gender = user.Gender,
            DateOfBirth = user.DateOfBirth,
            CreatedAt = user.CreatedAt,
            IsActive = user.IsActive,
            IsCurrentAdmin = user.Id == currentAdminId,
            OrderCount = await orders.CountAsync(ct),
            DeliveredCount = await orders.CountAsync(o => o.Status == OrderStatus.Delivered, ct),
            TotalSpent = await orders.Where(o => o.Status == OrderStatus.Delivered).SumAsync(o => (decimal?)o.TotalAmount, ct) ?? 0m,
            Orders = recent
        };
    }

    public async Task<CustomerChangeResult> SetActiveAsync(string id, bool active, string currentAdminId, CancellationToken ct = default)
    {
        if (id == currentAdminId)
        {
            return CustomerChangeResult.NotAllowed;
        }

        // Seuls les comptes clients sont gérés ici : jamais un administrateur.
        var exists = await ClientQuery.Clients(db).AnyAsync(u => u.Id == id, ct);
        if (!exists)
        {
            return CustomerChangeResult.NotFound;
        }

        var user = await users.FindByIdAsync(id);
        if (user is null)
        {
            return CustomerChangeResult.NotFound;
        }

        user.IsActive = active;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Mise à jour du compte impossible : " + string.Join(", ", result.Errors.Select(e => e.Description)));
        }

        // Nouveau « tampon de sécurité » : les connexions déjà ouvertes de ce compte sont invalidées à leur prochaine vérification.
        if (!active)
        {
            await users.UpdateSecurityStampAsync(user);
        }

        return CustomerChangeResult.Changed;
    }
}
