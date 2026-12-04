using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Configurations;

public class PromoCodeConfiguration : IEntityTypeConfiguration<PromoCode>
{
    public void Configure(EntityTypeBuilder<PromoCode> builder)
    {
        // Code unique (le code est toujours enregistré en majuscules).
        builder.HasIndex(p => p.Code).IsUnique();

        builder.Property(p => p.DiscountValue).HasPrecision(18, 3);
        builder.Property(p => p.MinimumOrderAmount).HasPrecision(18, 3);
        builder.Property(p => p.DiscountType).HasConversion<int>();

        builder.ToTable("PromoCodes", t =>
        {
            t.HasCheckConstraint("CK_PromoCodes_Value", "`DiscountValue` > 0");
            t.HasCheckConstraint("CK_PromoCodes_Period", "`EndDate` >= `StartDate`");
        });
    }
}
