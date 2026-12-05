using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Configurations;

public class CartPromoConfiguration : IEntityTypeConfiguration<CartPromo>
{
    public void Configure(EntityTypeBuilder<CartPromo> builder)
    {
        builder.ToTable("CartPromos");

        // Un seul code appliqué à la fois par client.
        builder.HasIndex(c => c.UserId).IsUnique();

        builder.HasOne(c => c.User)
               .WithMany()
               .HasForeignKey(c => c.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(c => c.PromoCode)
               .WithMany()
               .HasForeignKey(c => c.PromoCodeId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
