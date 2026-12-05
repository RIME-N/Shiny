using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shiny.Web.Models.Entities;

namespace Shiny.Web.Data.Configurations;

public class FavoriteConfiguration : IEntityTypeConfiguration<Favorite>
{
    public void Configure(EntityTypeBuilder<Favorite> builder)
    {
        // Sans DbSet dans ApplicationDbContext, EF nommerait la table « Favorite » : on fixe le nom du cahier des charges.
        builder.ToTable("Favorites");

        // Un produit n'est favori qu'une fois par client (cahier des charges, § 15.8).
        builder.HasIndex(f => new { f.UserId, f.ProductId }).IsUnique();

        builder.HasOne(f => f.User)
               .WithMany()
               .HasForeignKey(f => f.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        // Produit supprimé : il disparaît des favoris.
        builder.HasOne(f => f.Product)
               .WithMany()
               .HasForeignKey(f => f.ProductId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
