using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Configurations;

public class PromoCodeUsageConfiguration : IEntityTypeConfiguration<PromoCodeUsage>
{
    public void Configure(EntityTypeBuilder<PromoCodeUsage> builder)
    {
        builder.ToTable("PromoCodeUsages");
        builder.HasIndex(u => new { u.PromoCodeId, u.UserId });
        builder.Property(u => u.DiscountAmount).HasPrecision(18, 3);

        // Un code utilisé dans des commandes ne peut pas être supprimé : on le désactive (l'historique reste correct).
        builder.HasOne(u => u.PromoCode)
               .WithMany()
               .HasForeignKey(u => u.PromoCodeId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(u => u.User)
               .WithMany()
               .HasForeignKey(u => u.UserId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
