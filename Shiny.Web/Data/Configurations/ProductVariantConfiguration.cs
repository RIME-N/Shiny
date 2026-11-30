using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Configurations;

public class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.Property(v => v.VariantPrice).HasPrecision(10, 3);

        builder.HasIndex(v => v.Sku).IsUnique();

        builder.HasOne(v => v.Product)
               .WithMany(p => p.Variants)
               .HasForeignKey(v => v.ProductId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_ProductVariants_Stock", "`StockQuantity` >= 0");
            t.HasCheckConstraint("CK_ProductVariants_Price", "`VariantPrice` IS NULL OR `VariantPrice` >= 0");
        });
    }
}
