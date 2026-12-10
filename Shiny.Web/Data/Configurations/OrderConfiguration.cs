using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasIndex(o => o.OrderNumber).IsUnique();
        builder.HasIndex(o => new { o.UserId, o.OrderDate });
        builder.HasIndex(o => new { o.Status, o.OrderDate });

        builder.Property(o => o.Status).HasConversion<int>();
        builder.Property(o => o.PaymentMethod).HasConversion<int>();
        builder.Property(o => o.PaymentStatus).HasConversion<int>();

        builder.Property(o => o.Subtotal).HasPrecision(18, 3);
        builder.Property(o => o.ProductDiscountTotal).HasPrecision(18, 3);
        builder.Property(o => o.CouponDiscountTotal).HasPrecision(18, 3);
        builder.Property(o => o.ShippingCost).HasPrecision(18, 3);
        builder.Property(o => o.TotalAmount).HasPrecision(18, 3);

        // Un client ne peut pas être supprimé tant qu'il a des commandes (historique commercial).
        builder.HasOne(o => o.User)
               .WithMany()
               .HasForeignKey(o => o.UserId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(o => o.PromoCode)
               .WithMany()
               .HasForeignKey(o => o.PromoCodeId)
               .OnDelete(DeleteBehavior.SetNull);

        builder.ToTable("Orders", t => t.HasCheckConstraint("CK_Orders_Total", "`TotalAmount` >= 0"));
    }
}

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.Property(i => i.RegularUnitPrice).HasPrecision(18, 3);
        builder.Property(i => i.UnitPrice).HasPrecision(18, 3);
        builder.Property(i => i.DiscountAmount).HasPrecision(18, 3);
        builder.Property(i => i.LineTotal).HasPrecision(18, 3);

        builder.HasIndex(i => i.ProductId);
        builder.HasIndex(i => i.ProductVariantId);

        builder.HasOne(i => i.Order)
               .WithMany(o => o.Items)
               .HasForeignKey(i => i.OrderId)
               .OnDelete(DeleteBehavior.Cascade);

        // Produit ou variante utilisés dans une commande : suppression refusée (l'administration propose la désactivation).
        builder.HasOne(i => i.Product)
               .WithMany()
               .HasForeignKey(i => i.ProductId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.ProductVariant)
               .WithMany()
               .HasForeignKey(i => i.ProductVariantId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable("OrderItems", t => t.HasCheckConstraint("CK_OrderItems_Quantity", "`Quantity` > 0"));
    }
}

public class OrderAddressConfiguration : IEntityTypeConfiguration<OrderAddress>
{
    public void Configure(EntityTypeBuilder<OrderAddress> builder)
    {
        builder.HasIndex(a => a.OrderId).IsUnique();
        builder.HasIndex(a => a.Region);

        builder.HasOne(a => a.Order)
               .WithOne(o => o.Address)
               .HasForeignKey<OrderAddress>(a => a.OrderId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.ToTable("OrderAddresses");
    }
}
