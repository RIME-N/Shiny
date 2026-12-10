using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Configurations;

public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.HasIndex(m => new { m.ProductVariantId, m.CreatedAt });
        builder.HasIndex(m => m.CreatedAt);
        builder.Property(m => m.Reason).HasConversion<int>();

        // On garde l'historique d'une variante même si elle est supprimée plus tard : pas de suppression en cascade.
        builder.HasOne(m => m.ProductVariant).WithMany().HasForeignKey(m => m.ProductVariantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(m => m.Order).WithMany().HasForeignKey(m => m.OrderId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.SetNull);

        builder.ToTable("StockMovements");
    }
}
