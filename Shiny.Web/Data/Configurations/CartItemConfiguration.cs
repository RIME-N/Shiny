using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Configurations;

public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        // Une variante n'apparaît qu'une fois par panier : un nouvel ajout augmente la quantité.
        builder.HasIndex(i => new { i.CartId, i.ProductVariantId }).IsUnique();

        builder.HasOne(i => i.Cart)
               .WithMany(c => c.Items)
               .HasForeignKey(i => i.CartId)
               .OnDelete(DeleteBehavior.Cascade);

        // Variante supprimée par l'administration : la ligne de panier est retirée.
        // (Un panier n'est pas un historique ; les commandes, elles, utiliseront Restrict.)
        builder.HasOne(i => i.ProductVariant)
               .WithMany()
               .HasForeignKey(i => i.ProductVariantId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.ToTable(t => t.HasCheckConstraint("CK_CartItems_Quantity", "`Quantity` > 0"));
    }
}
