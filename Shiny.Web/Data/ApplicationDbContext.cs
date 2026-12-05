using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data;

// IdentityDbContext ajoute les tables des utilisateurs et des rôles (AspNet*).
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    // Partie 4, lot A : panier.
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Obligatoire : configure les tables Identity.
        base.OnModelCreating(modelBuilder);

        // Charge automatiquement toutes les classes de Data/Configurations.
        // Les parties suivantes ajoutent un fichier sans réécrire celui-ci.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
