using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Configurations;

public class ProductDiscountConfiguration : IEntityTypeConfiguration<ProductDiscount>
{
    public void Configure(EntityTypeBuilder<ProductDiscount> builder)
    {
        builder.Property(d => d.DiscountValue).HasPrecision(10, 3);
        builder.Property(d => d.DiscountType).HasConversion<int>();

        // Recherche des soldes en cours d'un produit (catalogue, panier, commande).
        builder.HasIndex(d => new { d.ProductId, d.IsActive, d.StartDate, d.EndDate });

        // Produit supprimé : ses soldes disparaissent (les commandes gardent leurs prix figés).
        builder.HasOne(d => d.Product)
               .WithMany(p => p.Discounts)
               .HasForeignKey(d => d.ProductId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.ToTable("ProductDiscounts", t =>
        {
            t.HasCheckConstraint("CK_ProductDiscounts_Value", "`DiscountValue` > 0");
            t.HasCheckConstraint("CK_ProductDiscounts_Period", "`EndDate` >= `StartDate`");
        });
    }
}
